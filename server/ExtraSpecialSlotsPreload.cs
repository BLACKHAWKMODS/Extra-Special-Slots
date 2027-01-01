using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace BlackHawk.ExtraSpecialSlots;

/// <summary>
/// Adds SpecialSlot5-9 to compatible pockets templates.
/// Native game slots 1-4, including Camera, are never created or modified.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public sealed class ExtraSpecialSlotsPreload(
    TemplateTable templateTable,
    ISptLogger<ExtraSpecialSlotsPreload> logger) : IOnLoad
{
    private static readonly string[] CompatiblePocketsTemplateIds =
    [
        "627a4e6b255f7527fb05a0f6",
        "65e080be269cbd5c5005e529"
    ];

    private static readonly string[] BlackHawkExtraSlotIds =
    [
        "SpecialSlot5",
        "SpecialSlot6",
        "SpecialSlot7",
        "SpecialSlot8",
        "SpecialSlot9"
    ];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var runId = Guid.NewGuid().ToString("N")[..8];
        if (templateTable.Items is null)
        {
            logger.Error($"[ESS][SERVER][startup] run={runId}; TemplateTable.Items is null. No extra slots were added.");
            return Task.CompletedTask;
        }

        var itemsTable = templateTable.Items;
        var processed = 0;
        var addedTotal = 0;
        var failedTotal = 0;
        var vanillaCameraSlotFound = false;

        DebugLog("startup", $"run={runId}; phase=PostLoad+1; templates={CompatiblePocketsTemplateIds.Length}; requestedSlots=[{string.Join(",", BlackHawkExtraSlotIds)}].");

        foreach (var pocketsId in CompatiblePocketsTemplateIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                DebugLog("template.lookup", $"run={runId}; templateId={pocketsId}; itemsTableType={itemsTable.GetType().FullName}.");
                var equipmentTemplate = FindPocketsTemplate(itemsTable, pocketsId);
                if (equipmentTemplate is null)
                {
                    failedTotal++;
                    logger.Warning($"[ESS][SERVER][template.lookup] run={runId}; Pockets template {pocketsId} was not found in TemplateTable.Items.");
                    continue;
                }

                DebugLog("template.found", $"run={runId}; templateId={pocketsId}; type={equipmentTemplate.GetType().FullName}.");
                var slots = GetSlots(equipmentTemplate);
                if (slots is null)
                {
                    failedTotal++;
                    logger.Error($"[ESS][SERVER][template.slots] run={runId}; Pockets {pocketsId}; could not resolve Properties/Props -> Slots from template type {equipmentTemplate.GetType().FullName}.");
                    continue;
                }

                var before = slots.Cast<object>()
                    .Select(slot => GetSlotId(slot) ?? "<unnamed>")
                    .ToArray();

                var existingIds = before
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                vanillaCameraSlotFound |= existingIds.Any(IsCameraSlotName);
                DebugLog("template.slots.before", $"run={runId}; templateId={pocketsId}; count={before.Length}; slots=[{string.Join(", ", before)}]; cameraFound={existingIds.Any(IsCameraSlotName)}.");

                var source = slots.Cast<object>()
                    .FirstOrDefault(slot => string.Equals(GetSlotId(slot), "SpecialSlot3", StringComparison.OrdinalIgnoreCase))
                    ?? slots.Cast<object>()
                    .FirstOrDefault(slot => string.Equals(GetSlotId(slot), "SpecialSlot1", StringComparison.OrdinalIgnoreCase));

                if (source is null)
                {
                    failedTotal++;
                    logger.Error($"[ESS][SERVER][template.source] run={runId}; Pockets {pocketsId}; neither SpecialSlot3 nor SpecialSlot1 was found. No extra slots were added to this template.");
                    continue;
                }

                DebugLog("template.source", $"run={runId}; templateId={pocketsId}; sourceId={GetSlotId(source)}; sourceType={source.GetType().FullName}.");

                var addedForTemplate = 0;
                foreach (var id in BlackHawkExtraSlotIds)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (existingIds.Contains(id))
                    {
                        DebugLog("slot.exists", $"run={runId}; templateId={pocketsId}; slot={id}; action=preserve-existing.");
                        continue;
                    }

                    try
                    {
                        var clone = DeepCloneSlot(source, id, out var failureReason);
                        if (clone is null)
                        {
                            failedTotal++;
                            logger.Error($"[ESS][SERVER][slot.clone] run={runId}; templateId={pocketsId}; slot={id}; source={GetSlotId(source)}; reason={failureReason}");
                            continue;
                        }

                        slots.Add(clone);
                        existingIds.Add(id);
                        addedTotal++;
                        addedForTemplate++;
                        DebugLog("slot.added", $"run={runId}; templateId={pocketsId}; slot={id}; cloneType={clone.GetType().FullName}; source={GetSlotId(source)}.");
                    }
                    catch (Exception ex)
                    {
                        failedTotal++;
                        logger.Error($"[ESS][SERVER][slot.clone] run={runId}; templateId={pocketsId}; slot={id}; unexpected exception while cloning/adding the slot.", ex);
                    }
                }

                processed++;
                DebugLog("template.complete", $"run={runId}; templateId={pocketsId}; added={addedForTemplate}; finalSlots=[{string.Join(", ", slots.Cast<object>().Select(GetSlotId))}].");
            }
            catch (Exception ex)
            {
                failedTotal++;
                logger.Error($"[ESS][SERVER][template.process] run={runId}; templateId={pocketsId}; unexpected exception while processing this pockets template.", ex);
            }
        }

        logger.Info(
            $"[ESS][SERVER][complete] run={runId}; added={addedTotal}; templatesProcessed={processed}/{CompatiblePocketsTemplateIds.Length}; failures={failedTotal}; vanillaCameraSlotFound={vanillaCameraSlotFound}.");

        DebugLog("complete", $"run={runId}; status={(failedTotal == 0 ? "success" : "completed-with-errors")}; added={addedTotal}; failures={failedTotal}.");
        return Task.CompletedTask;
    }

    private void DebugLog(string phase, string message)
    {
        // SPT's logger dispatcher applies sptLogger.json level and filter settings.
        logger.Debug($"[ESS][SERVER][{phase}] {message}");
    }

    private static bool IsCameraSlotName(string? value)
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

    private static object? FindPocketsTemplate(object itemsTable, string pocketsTemplateId)
    {
        if (itemsTable is not IEnumerable items)
        {
            return null;
        }

        foreach (var entry in items)
        {
            object? value = entry;
            object? key = null;

            if (entry is DictionaryEntry dictionaryEntry)
            {
                key = dictionaryEntry.Key;
                value = dictionaryEntry.Value;
            }
            else if (entry is not null)
            {
                key = entry.GetType().GetProperty("Key")?.GetValue(entry);
                value = entry.GetType().GetProperty("Value")?.GetValue(entry) ?? entry;
            }

            if (value is null)
            {
                continue;
            }

            var valueId = GetMember(value, "Id", "ID", "id", "_id")?.ToString();
            if (!string.Equals(key?.ToString(), pocketsTemplateId, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(valueId, pocketsTemplateId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return value;
        }

        return null;
    }

    private static IList? GetSlots(object template)
    {
        var props = GetMember(template, "Properties", "Props", "_props", "properties", "_properties");
        if (props is null)
        {
            return null;
        }

        return GetMember(props, "Slots", "_slots") as IList;
    }

    private static string? GetSlotId(object? slot)
    {
        if (slot is null)
        {
            return null;
        }

        var value = GetMember(slot, "Name", "name", "_name", "Id", "ID", "id", "_id", "SlotId", "slotId", "_slotId");
        return value?.ToString();
    }

    private static object? DeepCloneSlot(object source, string newId, out string failureReason)
    {
        failureReason = $"MemberwiseClone returned null for source type {source.GetType().FullName}.";
        var clone = ShallowClone(source);
        if (clone is null)
        {
            return null;
        }

        // Copy the mutable Properties -> Filters -> Filter/ExcludedFilter graph.
        var sourceProps = GetMember(source, "Properties", "Props", "_props", "properties", "_properties");
        if (sourceProps is not null)
        {
            var propsClone = ShallowClone(sourceProps);
            if (propsClone is null)
            {
                failureReason = $"Could not shallow-clone slot properties type {sourceProps.GetType().FullName}.";
                return null;
            }

            var sourceFiltersObject = GetMember(sourceProps, "Filters", "_filters");
            if (sourceFiltersObject is IEnumerable sourceFilters)
            {
                var filtersClone = CloneListLike(sourceFiltersObject);
                if (filtersClone is not IList targetFilters)
                {
                    failureReason = $"Could not clone Filters collection type {sourceFiltersObject.GetType().FullName}.";
                    return null;
                }

                targetFilters.Clear();
                foreach (var sourceFilter in sourceFilters)
                {
                    if (sourceFilter is null)
                    {
                        continue;
                    }

                    var filterClone = ShallowClone(sourceFilter);
                    if (filterClone is null)
                    {
                        failureReason = $"MemberwiseClone returned null for filter type {sourceFilter.GetType().FullName}.";
                        return null;
                    }

                    CloneCollectionMember(sourceFilter, filterClone, "Filter", "_filter");
                    CloneCollectionMember(sourceFilter, filterClone, "ExcludedFilter", "_excludedFilter");
                    targetFilters.Add(filterClone);
                }

                if (!SetMemberObject(propsClone, filtersClone, "Filters", "_filters"))
                {
                    failureReason = $"Could not assign cloned Filters collection to properties type {propsClone.GetType().FullName}.";
                    return null;
                }
            }

            if (!SetMemberObject(clone, propsClone, "Properties", "Props", "_props", "properties", "_properties"))
            {
                failureReason = $"Could not assign cloned properties type {propsClone.GetType().FullName} to slot type {clone.GetType().FullName}.";
                return null;
            }
        }

        if (!SetMember(clone, newId, "Name", "name", "_name", "Id", "ID", "id", "_id", "SlotId", "slotId", "_slotId"))
        {
            failureReason = $"Could not find a writable slot name/ID member on type {clone.GetType().FullName}.";
            return null;
        }

        failureReason = string.Empty;
        return clone;
    }

    private static object? ShallowClone(object source)
    {
        var memberwise = source.GetType().GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        return memberwise?.Invoke(source, null);
    }

    private static void CloneCollectionMember(object source, object clone, params string[] names)
    {
        var original = GetMember(source, names);
        var copied = CloneListLike(original);
        if (copied is not null)
        {
            SetMemberObject(clone, copied, names);
        }
    }

    private static object? CloneListLike(object? source)
    {
        if (source is not IEnumerable enumerable)
        {
            return null;
        }

        try
        {
            var copy = Activator.CreateInstance(source.GetType());
            if (copy is IList list)
            {
                foreach (var value in enumerable)
                {
                    list.Add(value);
                }

                return copy;
            }
        }
        catch
        {
            // The caller records the failed collection type/context.
        }

        return null;
    }

    private static object? GetMember(object obj, params string[] names)
    {
        var type = obj.GetType();

        foreach (var name in names)
        {
            var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop?.CanRead == true)
            {
                return prop.GetValue(obj);
            }

            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field is not null)
            {
                return field.GetValue(obj);
            }
        }

        return null;
    }

    private static bool SetMemberObject(object obj, object value, params string[] names)
    {
        var type = obj.GetType();
        foreach (var name in names)
        {
            var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop?.CanWrite == true && prop.PropertyType.IsInstanceOfType(value))
            {
                prop.SetValue(obj, value);
                return true;
            }

            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field is not null && field.FieldType.IsInstanceOfType(value))
            {
                field.SetValue(obj, value);
                return true;
            }
        }

        return false;
    }

    private static bool SetMember(object obj, string value, params string[] names)
    {
        var type = obj.GetType();

        foreach (var name in names)
        {
            var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop?.CanWrite == true && prop.PropertyType == typeof(string))
            {
                prop.SetValue(obj, value);
                return true;
            }

            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field?.FieldType == typeof(string))
            {
                field.SetValue(obj, value);
                return true;
            }
        }

        // Last-resort shape-based replacement: find the string member whose
        // current value is an existing SpecialSlot ID.
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (field.FieldType == typeof(string) &&
                string.Equals(field.GetValue(obj)?.ToString(), "SpecialSlot3", StringComparison.OrdinalIgnoreCase))
            {
                field.SetValue(obj, value);
                return true;
            }
        }

        foreach (var prop in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (prop.PropertyType == typeof(string) && prop.CanWrite &&
                string.Equals(prop.GetValue(obj)?.ToString(), "SpecialSlot3", StringComparison.OrdinalIgnoreCase))
            {
                prop.SetValue(obj, value);
                return true;
            }
        }

        return false;
    }
}
