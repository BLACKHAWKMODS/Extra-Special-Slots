using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using UnityEngine;
using UnityEngine.UI;

namespace BlackHawk.ExtraSpecialSlots.Client;

// Lays out the game's native SlotView objects. When the third row is shown,
// a LayoutElement reservation expands the pockets area so the backpack moves
// down rather than being covered by the extra row.
public sealed class SpecialSlotsLayout : MonoBehaviour, ILayoutGroup, ILayoutElement
{
    private RectOffset _padding = new RectOffset();
    private float _spacing;
    private bool _ready;
    private bool _applying;
    private bool _addedReserve;
    private float _oldMinHeight = -1f;
    private float _requiredHeight;
    private bool _lastOptionalRowVisible;

    private readonly List<SlotView> _views = new List<SlotView>();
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

    internal void Bind(SearchableSlotView pockets, SlotView template, SlotView[] views)
    {
        _pocketsView = pockets;
        _panel = transform as RectTransform;
        _views.Clear();

        foreach (var view in views)
        {
            if (view != null && view != template)
            {
                _views.Add(view);
            }
        }

        EnsureParentReservation();
        _lastOptionalRowVisible = ShouldShowOptionalRow();
    }

    internal void LogBindings()
    {
        ExtraSpecialSlotsPlugin.LogSource.LogInfo(
            $"Special-slot layout bound {_views.Count} views; optional row visible = {ShouldShowOptionalRow()}.");

        if (_views.Count < 6)
        {
            ExtraSpecialSlotsPlugin.LogSource.LogWarning("Special-slot layout has fewer than six views.");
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
            LayoutRebuilder.MarkLayoutForRebuild(_panel);
        }
    }

    private void LateUpdate()
    {
        if (!_ready)
        {
            return;
        }

        var optionalRowVisible = ShouldShowOptionalRow();
        if (optionalRowVisible != _lastOptionalRowVisible)
        {
            _lastOptionalRowVisible = optionalRowVisible;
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

        // Never hide an occupied slot if the option is switched off mid-session.
        for (var i = 6; i < _views.Count; i++)
        {
            var slot = _views[i]?.Slot;
            if (slot != null && slot.ContainedItem != null)
            {
                return true;
            }
        }

        return false;
    }

    private int VisibleSlotCount()
    {
        if (_views.Count <= 6 || !ShouldShowOptionalRow())
        {
            return Math.Min(6, _views.Count);
        }

        return _views.Count;
    }

    private void Measure()
    {
        if (!_ready)
        {
            return;
        }

        var cell = ItemViewFactory.GetCellPixelSize(new IntVec2(1, 1));
        var visibleCount = VisibleSlotCount();
        var rows = Math.Max(1, (visibleCount + 2) / 3);
        _requiredHeight = _padding.vertical + rows * cell.Y + Math.Max(0, rows - 1) * _spacing;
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

            for (var i = 0; i < _views.Count; i++)
            {
                var view = _views[i];
                if (view == null)
                {
                    continue;
                }

                var visible = i < visibleCount;
                if (view.gameObject.activeSelf != visible)
                {
                    view.gameObject.SetActive(visible);
                }

                if (!visible)
                {
                    continue;
                }

                var slotRect = view.transform as RectTransform;
                if (slotRect == null)
                {
                    continue;
                }

                slotRect.anchorMin = slotRect.anchorMax = new Vector2(0f, 1f);
                slotRect.sizeDelta = new Vector2(cell.X, cell.Y);
                slotRect.anchoredPosition = new Vector2(
                    _padding.left + (i % 3) * (cell.X + _spacing) + slotRect.pivot.x * cell.X,
                    -_padding.top - (i / 3) * (cell.Y + _spacing) - (1f - slotRect.pivot.y) * cell.Y);
            }

            _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _requiredHeight);
            ReserveParentHeight();
        }
        catch (Exception ex)
        {
            ExtraSpecialSlotsPlugin.LogSource.LogError("Special-slot layout failed: " + ex);
            // Do not repeatedly run a failed cosmetic layout.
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

            // Reserve enough height for the entire special-slot panel, including
            // the optional third row. This is measured in the parent coordinate
            // system, not estimated from screen pixels.
            var needed = Math.Max(0f, root.rect.yMax - panelBottom);
            var target = needed > 0f ? Math.Max(_oldMinHeight, needed) : _oldMinHeight;

            if (Mathf.Abs(_reserve.minHeight - target) > 1f)
            {
                _reserve.minHeight = target;
                LayoutRebuilder.MarkLayoutForRebuild(root);
            }
        }
        catch (Exception ex)
        {
            ExtraSpecialSlotsPlugin.LogSource.LogWarning("Could not reserve backpack spacing: " + ex.Message);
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
        }
        else
        {
            _reserve.minHeight = _oldMinHeight;
        }
    }
}
