using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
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
    public const string Version = "2.0.4";

    // Verified against Project Fika's Fika.HeadlessPlugin BepInPlugin attribute.
    private const string FikaHeadlessGuid = "com.fika.headless";
    private const string FikaCoreGuid = "com.fika.core";

    internal static ManualLogSource LogSource = null!;
    internal static ConfigEntry<bool> ShowAdditionalRow = null!;
    internal static ConfigEntry<bool> AllowCameraSlot = null!;
    internal static ConfigEntry<bool> EnableVerboseLogging = null!;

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
            "Allow use of the vanilla Camera slot. Disabled by default.");

        EnableVerboseLogging = Config.Bind(
            "Diagnostics",
            "EnableVerboseLogging",
            true,
            "Write detailed ExtraSpecialSlots client diagnostics to BepInEx/LogOutput.log. Disable to keep only warnings and errors.");

        ShowAdditionalRow.SettingChanged += (_, _) =>
            LogInfo("config.layout", $"ShowAdditionalRow changed to {ShowAdditionalRow.Value}.");

        AllowCameraSlot.SettingChanged += (_, _) =>
        {
            LogInfo("config.camera", $"AllowCameraSlot changed to {AllowCameraSlot.Value}.");
        };

        EnableVerboseLogging.SettingChanged += (_, _) =>
            LogInfo("config.diagnostics", $"EnableVerboseLogging changed to {EnableVerboseLogging.Value}.");

        LogInfo("bootstrap", $"Starting {Name} {Version}; target=SPT 5.0.1; runtime=Unity IL2CPP; verbose={EnableVerboseLogging.Value}.");
        var plugins = IL2CPPChainloader.Instance?.Plugins;
        var fikaCoreDetected = plugins != null && plugins.ContainsKey(FikaCoreGuid);
        var fikaHeadlessDetected = plugins != null && plugins.ContainsKey(FikaHeadlessGuid);
        LogDebug("fika.detect", $"FikaCore={fikaCoreDetected}; FikaHeadless={fikaHeadlessDetected}; headlessGuid={FikaHeadlessGuid}.");

        if (fikaHeadlessDetected)
        {
            LogInfo("fika.headless", "Fika Headless detected. Inventory UI and camera validation patches are intentionally skipped on the headless process.");
            return;
        }

        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<SpecialSlotsLayout>();
            ClassInjector.RegisterTypeInIl2Cpp<CameraSlotDisabledError>();
            LogInfo("bootstrap.injector", "SpecialSlotsLayout and CameraSlotDisabledError registered with Il2CppInterop.");
        }
        catch (Exception ex)
        {
            LogError("bootstrap.injector", "Could not register SpecialSlotsLayout. Client UI patches will not be installed.", ex);
            return;
        }

        try
        {
            new SpecialSlotsCreateSlotsPatch().Enable();
            LogInfo("patch.inventory", "SearchableSlotView.CreateSlots patch enabled.");
        }
        catch (Exception ex)
        {
            LogError("patch.inventory", "Failed to enable SearchableSlotView.CreateSlots patch.", ex);
        }

        try
        {
            new CameraSlotAvailabilityPatch().Enable();
            LogInfo("patch.camera", "Slot.CheckConditions camera validation patch enabled.");
        }
        catch (Exception ex)
        {
            LogError("patch.camera", "Failed to enable Slot.CheckConditions camera validation patch. AllowCameraSlot will not be enforced.", ex);
        }

        try
        {
            ModulePatch.Summarise(Name);
        }
        catch (Exception ex)
        {
            LogWarning("patch.summary", "SPT ModulePatch summary could not be printed: " + ex.Message);
        }

        LogInfo("bootstrap.complete", "Client initialization completed.");
    }

    internal static void LogInfo(string phase, string message)
    {
        LogSource.LogInfo($"[ESS][CLIENT][INFO][{phase}] {message}");
    }

    internal static void LogDebug(string phase, string message)
    {
        if (EnableVerboseLogging != null && EnableVerboseLogging.Value)
        {
            // Use Info so diagnostics remain visible in the standard BepInEx log without changing global log levels.
            LogSource.LogInfo($"[ESS][CLIENT][DEBUG][{phase}] {message}");
        }
    }

    internal static void LogWarning(string phase, string message)
    {
        LogSource.LogWarning($"[ESS][CLIENT][WARN][{phase}] {message}");
    }

    internal static void LogError(string phase, string message, Exception ex)
    {
        LogSource.LogError($"[ESS][CLIENT][ERROR][{phase}] {message}{Environment.NewLine}{ex}");
    }

    internal static void CreateSlotsPostfix(SearchableSlotView __instance, Item __0)
    {
        const string phase = "inventory.create-slots";
        try
        {
            if (__instance == null || __instance.Slot == null)
            {
                LogDebug(phase, "Ignored call because SearchableSlotView or its Slot is null.");
                return;
            }

            if (!string.Equals(__instance.Slot.ID, "Pockets", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (__0 is not CompoundItem compound)
            {
                LogWarning(phase, $"Pockets CreateSlots argument was not a CompoundItem. Actual type={__0?.GetType().FullName ?? "<null>"}.");
                return;
            }

            var panel = __instance._specSlotsPanel;
            var template = __instance._specSlotTemplate;
            if (panel == null || template == null)
            {
                LogWarning(phase, $"Special-slot panel/template unavailable. PanelNull={panel == null}; TemplateNull={template == null}.");
                return;
            }

            var panelRect = panel as RectTransform;
            if (panelRect == null)
            {
                LogWarning(phase, $"Special-slot panel is not a RectTransform. Actual type={panel.GetType().FullName}.");
                return;
            }

            // Bind to the actual inventory slot objects and their original order.
            // Do not infer the slot list from UI children or assume Camera uses SpecialSlot4.
            var allSlots = compound.Slots.Where(slot => slot != null).ToArray();
            var boundSlots = allSlots
                .Where(slot => slot.IsSpecial || IsCameraSlot(slot))
                .ToArray();

            var slotSummary = string.Join(" | ", allSlots.Select((slot, index) =>
                $"{index}:{slot.Name}/{slot.ID};special={slot.IsSpecial};camera={IsCameraSlot(slot)}"));
            LogDebug(phase, $"Pockets inventory item type={compound.GetType().FullName}; totalSlots={allSlots.Length}; boundSlots={boundSlots.Length}; panelChildren={panelRect.childCount}; slots=[{slotSummary}].");

            if (boundSlots.Length < 6)
            {
                LogWarning(phase,
                    $"Only {boundSlots.Length} special slots were found; expected at least 6. No custom layout was applied. All slots=[{slotSummary}].");
                return;
            }

            var cameraSlots = boundSlots.Where(IsCameraSlot).ToArray();
            if (cameraSlots.Length == 0)
            {
                LogWarning(phase,
                    "No Camera slot identity (Camera/CameraSlot/SpecialSlot4) was found in the bound inventory slots. The AllowCameraSlot setting cannot identify the camera slot until its runtime name/ID is known.");
            }
            else
            {
                LogDebug(phase, "Camera slot identity: " +
                    string.Join(", ", cameraSlots.Select(slot => $"Name={slot.Name}; ID={slot.ID}")) + ".");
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
                    LogDebug(phase, $"Disabled native HorizontalLayoutGroup. Padding={padding.left},{padding.right},{padding.top},{padding.bottom}; spacing={spacing}.");
                }
                else
                {
                    LogDebug(phase, "No HorizontalLayoutGroup was present; using zero padding/spacing defaults.");
                }

                layout = panelRect.gameObject.AddComponent<SpecialSlotsLayout>();
                layout.Initialize(padding, spacing);
            }

            layout.Bind(__instance, template, boundSlots);
            layout.Apply();
            layout.LogBindings();
            LayoutRebuilder.MarkLayoutForRebuild(panelRect);
            LogInfo(phase, $"Bound {boundSlots.Length} inventory slots to the native special-slot panel; optional row visible={layout.OptionalRowVisible}.");
        }
        catch (Exception ex)
        {
            LogError(phase, "Exception while binding or arranging the pockets special-slot panel.", ex);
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
        var method = AccessTools.Method(typeof(SearchableSlotView), nameof(SearchableSlotView.CreateSlots));
        if (method == null)
        {
            throw new MissingMethodException(typeof(SearchableSlotView).FullName, nameof(SearchableSlotView.CreateSlots));
        }

        ExtraSpecialSlotsPlugin.LogDebug("patch.inventory.target", method.ToString() ?? "SearchableSlotView.CreateSlots resolved.");
        return method;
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
        var method = AccessTools.Method(
            typeof(Slot),
            nameof(Slot.CheckConditions),
            new[] { typeof(Item), typeof(bool), typeof(bool) });

        if (method == null)
        {
            throw new MissingMethodException(typeof(Slot).FullName, nameof(Slot.CheckConditions));
        }

        ExtraSpecialSlotsPlugin.LogDebug("patch.camera.target", method.ToString() ?? "Slot.CheckConditions resolved.");
        return method;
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

        if (!_cameraBlockLogged)
        {
            _cameraBlockLogged = true;
            ExtraSpecialSlotsPlugin.LogDebug("camera.validation",
                $"Blocked normal placement into vanilla Camera slot. SlotName={__instance.Name}; SlotID={__instance.ID}; itemTpl={item.TemplateId}.");
        }

        __result = new CameraSlotDisabledError();
    }

    private static bool _cameraBlockLogged;
}

internal sealed class CameraSlotDisabledError : InventoryError
{
    public CameraSlotDisabledError(IntPtr pointer) : base(pointer)
    {
    }

    public CameraSlotDisabledError()
        : base(ClassInjector.DerivedConstructorPointer<CameraSlotDisabledError>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor<InventoryError>(this);
    }

    public override string GetLocalizedDescription()
    {
        return "The vanilla Camera slot is disabled. Enable 'AllowCameraSlot' in the F12 ExtraSpecialSlots configuration to use it.";
    }

    public override string ToString()
    {
        return GetLocalizedDescription();
    }
}
