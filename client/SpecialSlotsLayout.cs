using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using UnityEngine;
using UnityEngine.UI;

namespace BlackHawk.ExtraSpecialSlots.Client;

// Lays out the slot views by matching them to the real inventory Slot objects.
// The bound slot list, not the current child count, determines each cell position.
public sealed class SpecialSlotsLayout : MonoBehaviour, ILayoutGroup, ILayoutElement
{
    private RectOffset _padding = new RectOffset();
    private float _spacing;
    private bool _ready;
    private bool _applying;
    private bool _addedReserve;
    private float _oldMinHeight = -1f;
    private float _requiredHeight;
    private int _lastVisibleCount = -1;

    private readonly List<RectTransform?> _slotViews = new List<RectTransform?>();
    private Slot[] _boundSlots = Array.Empty<Slot>();
    private SlotView? _template;
    private SearchableSlotView? _pocketsView;
    private RectTransform? _panel;
    private LayoutElement? _reserve;

    public SpecialSlotsLayout(IntPtr pointer) : base(pointer)
    {
    }

    public float minWidth => -1f;
    public float preferredWidth => -1f;
    public float flexibleWidth => -1f;
    public float minHeight => _requiredHeight;
    public float preferredHeight => _requiredHeight;
    public float flexibleHeight => -1f;
    public int layoutPriority => 1;

    internal bool OptionalRowVisible => ShouldShowOptionalRow();

    internal void Initialize(RectOffset padding, float spacing)
    {
        _padding = new RectOffset(padding.left, padding.right, padding.top, padding.bottom);
        _spacing = spacing;
        _ready = true;
        EnsureParentReservation();
    }

    internal void Bind(SearchableSlotView pockets, SlotView template, Slot[] slots)
    {
        _pocketsView = pockets;
        _panel = transform as RectTransform;
        _template = template;
        _boundSlots = slots ?? Array.Empty<Slot>();
        RebuildSlotBindings();
        EnsureParentReservation();
        _lastVisibleCount = VisibleSlotCount();
        ExtraSpecialSlotsPlugin.LogDebug("layout.bind",
            $"Bound {_boundSlots.Length} inventory slots; panelChildren={_panel?.childCount ?? -1}; visibleCount={_lastVisibleCount}; optionalRow={ShouldShowOptionalRow()}.");
    }

    internal void LogBindings()
    {
        var found = _slotViews.Count(view => view != null);
        var missing = _slotViews
            .Select((view, index) => new { view, index })
            .Where(x => x.view == null)
            .Select(x => _boundSlots[x.index].Name ?? _boundSlots[x.index].ID)
            .ToArray();

        var bindings = _slotViews.Select((view, index) =>
        {
            var slot = _boundSlots[index];
            return $"{index}:{slot.Name}/{slot.ID}->{(view == null ? "MISSING" : view.name)}";
        });

        ExtraSpecialSlotsPlugin.LogDebug("layout.bindings",
            $"BoundViews={found}/{_boundSlots.Length}; missing=[{string.Join(", ", missing)}]; mapping=[{string.Join(" | ", bindings)}].");

        if (missing.Length > 0)
        {
            ExtraSpecialSlotsPlugin.LogWarning("layout.bindings",
                "UI views were not found for slot(s): " + string.Join(", ", missing) +
                ". Each missing slot keeps its own empty grid cell; later slots are not compacted.");
        }
    }

    public void CalculateLayoutInputHorizontal() => Measure();
    public void CalculateLayoutInputVertical() => Measure();
    public void SetLayoutHorizontal() => Apply();
    public void SetLayoutVertical() => Apply();

    private void OnEnable()
    {
        if (_ready)
        {
            Apply();
            if (_panel != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild(_panel);
            }
        }
    }

    private void OnTransformChildrenChanged()
    {
        if (_ready && _panel != null)
        {
            RebuildSlotBindings();
            LayoutRebuilder.MarkLayoutForRebuild(_panel);
        }
    }

    private void LateUpdate()
    {
        if (!_ready)
        {
            return;
        }

        var desiredCount = VisibleSlotCount();
        var optionalRowVisible = ShouldShowOptionalRow();
        var expectedHeight = CalculateRequiredHeight(desiredCount);
        if (desiredCount != _lastVisibleCount || Mathf.Abs(expectedHeight - _requiredHeight) > 1f)
        {
            ExtraSpecialSlotsPlugin.LogDebug("layout.option",
                $"Optional row visibility/count changed. VisibleSlots={desiredCount}; optionalRow={optionalRowVisible}; requiredHeight={expectedHeight:0.0}.");
            _lastVisibleCount = desiredCount;
            Apply();
            if (_panel != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild(_panel);
            }
        }

        ReserveParentHeight();
    }

    private bool ShouldShowOptionalRow()
    {
        if (ExtraSpecialSlotsPlugin.ShowAdditionalRow != null &&
            ExtraSpecialSlotsPlugin.ShowAdditionalRow.Value)
        {
            return true;
        }

        // Do not hide an occupied optional slot when the setting is switched off.
        foreach (var slot in _boundSlots)
        {
            if (slot == null || !TryGetSlotNumber(slot.Name, out var number) || number < 7 || number > 9)
            {
                continue;
            }

            if (slot.ContainedItem != null)
            {
                return true;
            }
        }

        return false;
    }

    private int VisibleSlotCount()
    {
        if (_boundSlots.Length <= 6 || !ShouldShowOptionalRow())
        {
            return Math.Min(6, _boundSlots.Length);
        }

        return _boundSlots.Length;
    }

    private static bool TryGetSlotNumber(string? name, out int number)
    {
        number = 0;
        const string prefix = "SpecialSlot";
        return !string.IsNullOrEmpty(name) &&
               name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
               int.TryParse(name.Substring(prefix.Length), out number);
    }

    private float CalculateRequiredHeight(int visibleCount)
    {
        var cell = ItemViewFactory.GetCellPixelSize(new IntVec2(1, 1));
        var rows = Math.Max(1, (visibleCount + 2) / 3);
        return _padding.vertical + rows * cell.Y + Math.Max(0, rows - 1) * _spacing;
    }

    private void Measure()
    {
        if (!_ready)
        {
            return;
        }

        _requiredHeight = CalculateRequiredHeight(VisibleSlotCount());
        if (_slotViews.Count != _boundSlots.Length)
        {
            RebuildSlotBindings();
        }
    }

    private void RebuildSlotBindings()
    {
        if (_panel == null)
        {
            return;
        }

        _slotViews.Clear();
        var claimed = new HashSet<int>();

        var bindingResults = new List<string>();
        foreach (var boundSlot in _boundSlots)
        {
            RectTransform? match = null;
            var matchedChildIndex = -1;

            for (var i = 0; i < _panel.childCount; i++)
            {
                var child = _panel.GetChild(i);
                if (claimed.Contains(i))
                {
                    continue;
                }

                var view = child.GetComponent<SlotView>();
                if (view == null || view == _template || view.Slot == null)
                {
                    continue;
                }

                if (!SameSlot(view.Slot, boundSlot))
                {
                    continue;
                }

                match = child as RectTransform;
                matchedChildIndex = i;
                claimed.Add(i);
                break;
            }

            // Retain a blank cell for an unmapped slot instead of shifting all later slots.
            _slotViews.Add(match);
            bindingResults.Add($"{boundSlot.Name}/{boundSlot.ID}->{(match == null ? "MISSING" : $"child[{matchedChildIndex}] '{match.name}'")}");
        }

        ExtraSpecialSlotsPlugin.LogDebug("layout.bind.scan",
            $"panelChildren={_panel.childCount}; slots={_boundSlots.Length}; claimedViews={claimed.Count}; bindings=[{string.Join(" | ", bindingResults)}].");
    }

    private static bool SameSlot(Slot left, Slot right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(left.Name) &&
            string.Equals(left.Name, right.Name, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return !string.IsNullOrEmpty(left.ID) &&
               string.Equals(left.ID, right.ID, StringComparison.OrdinalIgnoreCase);
    }

    private void EnsureParentReservation()
    {
        if (_pocketsView == null || _reserve != null)
        {
            return;
        }

        _reserve = _pocketsView.GetComponent<LayoutElement>();
        if (_reserve == null)
        {
            _reserve = _pocketsView.gameObject.AddComponent<LayoutElement>();
            _addedReserve = true;
        }
        else
        {
            _oldMinHeight = _reserve.minHeight;
        }
    }

    internal void Apply()
    {
        if (!_ready || _applying || !isActiveAndEnabled || _panel == null)
        {
            return;
        }

        _applying = true;
        try
        {
            var horizontal = GetComponent<HorizontalLayoutGroup>();
            if (horizontal != null && horizontal.enabled)
            {
                horizontal.enabled = false;
            }

            var cell = ItemViewFactory.GetCellPixelSize(new IntVec2(1, 1));
            var visibleCount = VisibleSlotCount();
            Measure();

            for (var i = 0; i < _slotViews.Count; i++)
            {
                var rect = _slotViews[i];
                if (rect == null)
                {
                    continue;
                }

                var show = i < visibleCount;
                if (rect.gameObject.activeSelf != show)
                {
                    rect.gameObject.SetActive(show);
                }

                if (!show)
                {
                    continue;
                }

                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(cell.X, cell.Y);
                rect.anchoredPosition = new Vector2(
                    _padding.left + (i % 3) * (cell.X + _spacing) + rect.pivot.x * cell.X,
                    -_padding.top - (i / 3) * (cell.Y + _spacing) - (1f - rect.pivot.y) * cell.Y);
            }

            _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _requiredHeight);
            ReserveParentHeight();
            ExtraSpecialSlotsPlugin.LogDebug("layout.apply",
                $"Applied {visibleCount}/{_boundSlots.Length} slot cells; cell={cell.X}x{cell.Y}; panelSize={_panel.rect.width:0.0}x{_panel.rect.height:0.0}.");
        }
        catch (Exception ex)
        {
            ExtraSpecialSlotsPlugin.LogError("layout.apply", "Exception while arranging slot views.", ex);
            enabled = false;
        }
        finally
        {
            _applying = false;
        }
    }

    private void ReserveParentHeight()
    {
        if (!_ready || _panel == null || _pocketsView == null || _reserve == null)
        {
            return;
        }

        try
        {
            var root = (RectTransform)_pocketsView.transform;
            var panelBottom = root.InverseTransformPoint(
                _panel.TransformPoint(new Vector3(_panel.rect.xMin, _panel.rect.yMin, 0f))).y;

            var needed = Math.Max(0f, root.rect.yMax - panelBottom);
            var target = needed > 0f ? Math.Max(_oldMinHeight, needed) : _oldMinHeight;

            if (Mathf.Abs(_reserve.minHeight - target) > 1f)
            {
                var previous = _reserve.minHeight;
                _reserve.minHeight = target;
                ExtraSpecialSlotsPlugin.LogDebug("layout.backpack-reserve",
                    $"Pockets minHeight changed {previous:0.0} -> {target:0.0}; required={needed:0.0}; previousBase={_oldMinHeight:0.0}.");
                LayoutRebuilder.MarkLayoutForRebuild(root);
            }
        }
        catch (Exception ex)
        {
            ExtraSpecialSlotsPlugin.LogWarning("layout.backpack-reserve", "Could not reserve backpack spacing: " + ex);
        }
    }

    private void OnDestroy()
    {
        if (_reserve == null)
        {
            return;
        }

        if (_addedReserve)
        {
            UnityEngine.Object.Destroy(_reserve);
            ExtraSpecialSlotsPlugin.LogDebug("layout.cleanup", "Removed the temporary pockets LayoutElement reservation.");
        }
        else
        {
            _reserve.minHeight = _oldMinHeight;
            ExtraSpecialSlotsPlugin.LogDebug("layout.cleanup", $"Restored existing pockets LayoutElement minHeight to {_oldMinHeight:0.0}.");
        }
    }
}
