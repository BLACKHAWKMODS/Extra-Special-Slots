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
    public const string Version = "2.0.3";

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
            "Allow use of the vanilla Camera slot (SpecialSlot4). Disabled by default.");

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

    internal static void CreateSlotsPostfix(SearchableSlotView __instance, Item __0)
    {
        try
        {
            if (__instance == null || __instance.Slot == null ||
                !string.Equals(__instance.Slot.ID, "Pockets", StringComparison.OrdinalIgnoreCase) ||
                __0 is not CompoundItem compound)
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

            // Bind to the actual inventory slot objects and their original order.
            // Do not infer the slot list from UI children or from Slot.ID prefixes:
            // the vanilla Camera slot may have a different name from SpecialSlotN.
            var boundSlots = compound.Slots
                .Where(slot => slot != null && (slot.IsSpecial || IsCameraSlot(slot)))
                .ToArray();

            if (boundSlots.Length < 6)
            {
                var names = string.Join(", ", boundSlots.Select(slot => $"{slot.Name} [{slot.ID}]"));
                LogSource.LogWarning(
                    $"ExtraSpecialSlots: only {boundSlots.Length} special slots were found in the pockets item: [{names}]. Expected at least 6; leaving the native layout unchanged.");
                return;
            }

            var cameraSlots = boundSlots.Where(IsCameraSlot).ToArray();
            if (cameraSlots.Length == 0)
            {
                LogSource.LogWarning(
                    "ExtraSpecialSlots: no Camera slot identity (Camera/CameraSlot/SpecialSlot4) was found in the bound inventory slots. AllowCameraSlot cannot gate a slot until its runtime identity is known.");
            }
            else
            {
                LogSource.LogInfo(
                    "ExtraSpecialSlots: Camera slot identity = " +
                    string.Join(", ", cameraSlots.Select(slot => $"Name={slot.Name}, ID={slot.ID}")) + ".");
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

            layout.Bind(__instance, template, boundSlots);
            layout.Apply();
            layout.LogBindings();
            LayoutRebuilder.MarkLayoutForRebuild(panelRect);
        }
        catch (Exception e)
        {
            // A cosmetic inventory patch must never prevent the inventory screen opening.
            LogSource.LogError($"ExtraSpecialSlots: failed to arrange the special-slot panel: {e}");
        }
    }

    internal static bool IsCameraSlot(Slot slot)
    {
        if (slot == null)
        {
            return false;
        }

        return IsCameraSlotIdentity(slot.Name) || IsCameraSlotIdentity(slot.ID);
    }

    private static bool IsCameraSlotIdentity(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return string.Equals(value, "Camera", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(value, "CameraSlot", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(value, "SpecialSlot4", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Camera", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class SpecialSlotsCreateSlotsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(SearchableSlotView), nameof(SearchableSlotView.CreateSlots));
    }

    [PatchPostfix]
    public static void Postfix(SearchableSlotView __instance, Item __0)
    {
        ExtraSpecialSlotsPlugin.CreateSlotsPostfix(__instance, __0);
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
            !ExtraSpecialSlotsPlugin.IsCameraSlot(__instance) ||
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
        return "The vanilla Camera slot is disabled. Enable 'AllowCameraSlot' in the F12 ExtraSpecialSlots configuration to use it.";
    }

    public override string ToString()
    {
        return GetLocalizedDescription();
    }
}
