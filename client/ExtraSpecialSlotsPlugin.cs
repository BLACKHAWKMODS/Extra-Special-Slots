using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using Diz.LanguageExtensions;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.UI;

namespace BlackHawk.ExtraSpecialSlots.Client;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("com.sptushonka.core")]
[BepInDependency("com.fika.headless", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class ExtraSpecialSlotsPlugin : BasePlugin
{
    public const string Guid = "blackhawk.extraspecialslots.client";
    public const string Name = "ExtraSpecialSlots";
    public const string Version = "2.0.1";

    private const string FikaHeadlessGuid = "com.fika.headless";

    internal static ManualLogSource LogSource = null!;
    internal static ConfigEntry<bool> ShowAdditionalRow = null!;
    internal static ConfigEntry<bool> AllowCameraSlot = null!;

    public override void Load()
    {
        LogSource = Log;
        ShowAdditionalRow = Config.Bind(
            "Layout",
            "ShowAdditionalRow",
            false,
            "Show the optional third row (SpecialSlot7-9). The row also stays visible automatically while it contains items.");

        AllowCameraSlot = Config.Bind(
            "Special Slots",
            "AllowCameraSlot",
            false,
            "Allow items in TSC's Camera/Uplink slot (SpecialSlot4). Disabled by default.");

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaHeadlessGuid))
        {
            Log.LogInfo($"{Name} {Version}: Fika Headless detected; client UI patches skipped.");
            return;
        }

        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<SpecialSlotsLayout>();

            new CameraSlotAvailabilityPatch().Enable();
            new SpecialSlotsCreateSlotsPatch().Enable();
            ModulePatch.Summarise(Name);

            Log.LogInfo($"{Name} {Version}: SPT 5.0.1 IL2CPP inventory patch installed.");
        }
        catch (Exception e)
        {
            Log.LogError($"{Name}: failed to install the Special Slots UI patch: {e}");
        }
    }

    internal static void CreateSlotsPostfix(SearchableSlotView __instance)
    {
        try
        {
            if (__instance == null || __instance.Slot == null ||
                !string.Equals(__instance.Slot.ID, "Pockets", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var panel = __instance._specSlotsPanel;
            var template = __instance._specSlotTemplate;
            if (panel == null || template == null)
            {
                LogSource.LogWarning("ExtraSpecialSlots: the special-slot panel/template is unavailable.");
                return;
            }

            var panelRect = panel as RectTransform;
            if (panelRect == null)
            {
                LogSource.LogWarning("ExtraSpecialSlots: the special-slot panel has no RectTransform.");
                return;
            }

            var views = new List<SlotView>();
            for (var i = 0; i < panelRect.childCount; i++)
            {
                var child = panelRect.GetChild(i);
                var view = child.GetComponent<SlotView>();
                if (view == null || view == template || view.Slot == null)
                {
                    continue;
                }

                var slotId = view.Slot.ID;
                if (slotId.StartsWith("SpecialSlot", StringComparison.OrdinalIgnoreCase) &&
                    TryGetSlotNumber(slotId, out _))
                {
                    views.Add(view);
                }
            }

            views.Sort((left, right) =>
            {
                TryGetSlotNumber(left.Slot.ID, out var leftNumber);
                TryGetSlotNumber(right.Slot.ID, out var rightNumber);
                return leftNumber.CompareTo(rightNumber);
            });

            // SPT supplies SpecialSlot1-3; TSC can register SpecialSlot4 for Camera/Uplink.
            // This mod supplies SpecialSlot5-6 and optional SpecialSlot7-9.
            if (views.Count < 6)
            {
                LogSource.LogWarning($"ExtraSpecialSlots: found {views.Count} special-slot views; expected at least 6. The native layout was left unchanged.");
                return;
            }

            var layout = panelRect.GetComponent<SpecialSlotsLayout>();
            if (layout == null)
            {
                var horizontal = panel.GetComponent<HorizontalLayoutGroup>();
                var padding = horizontal != null ? horizontal.padding : new RectOffset();
                var spacing = horizontal != null ? horizontal.spacing : 0f;

                if (horizontal != null)
                {
                    horizontal.enabled = false;
                }

                layout = panelRect.gameObject.AddComponent<SpecialSlotsLayout>();
                layout.Initialize(padding, spacing);
            }

            layout.Bind(__instance, template, views.ToArray());
            layout.Apply();
            layout.LogBindings();
            LayoutRebuilder.MarkLayoutForRebuild(panelRect);

            LogSource.LogInfo($"ExtraSpecialSlots: arranged {views.Count} special-slot views; optional row visible = {layout.OptionalRowVisible}.");
        }
        catch (Exception e)
        {
            // A cosmetic inventory patch must never prevent the inventory screen opening.
            LogSource.LogError($"ExtraSpecialSlots: failed to arrange the special-slot panel: {e}");
        }
    }

    private static bool TryGetSlotNumber(string slotId, out int number)
    {
        number = 0;
        const string prefix = "SpecialSlot";
        return slotId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
               int.TryParse(slotId.Substring(prefix.Length), out number);
    }
}

public sealed class SpecialSlotsCreateSlotsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(SearchableSlotView), nameof(SearchableSlotView.CreateSlots));
    }

    [PatchPostfix]
    public static void Postfix(SearchableSlotView __instance)
    {
        ExtraSpecialSlotsPlugin.CreateSlotsPostfix(__instance);
    }
}

internal sealed class CameraSlotAvailabilityPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(Slot),
            nameof(Slot.CheckConditions),
            new[] { typeof(Item), typeof(bool), typeof(bool) });
    }

    [PatchPostfix]
    private static void Postfix(
        Slot __instance,
        Item item,
        bool ignoreRestrictions,
        ref Option<bool> __result)
    {
        if (ExtraSpecialSlotsPlugin.AllowCameraSlot.Value ||
            ignoreRestrictions ||
            __instance == null ||
            item == null ||
            !string.Equals(__instance.ID, "SpecialSlot4", StringComparison.OrdinalIgnoreCase) ||
            __result.Failed)
        {
            return;
        }

        __result = new CameraSlotDisabledError();
    }
}

internal sealed class CameraSlotDisabledError : InventoryError
{
    public override string GetLocalizedDescription()
    {
        return "Camera slot is disabled. Enable 'AllowCameraSlot' in the F12 ExtraSpecialSlots configuration to use it.";
    }

    public override string ToString()
    {
        return GetLocalizedDescription();
    }
}
