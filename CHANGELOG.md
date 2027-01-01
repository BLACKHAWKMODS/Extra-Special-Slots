# v2.0.4 — SPT 5.0.1

- Added structured client diagnostics with phase labels and a F12 `EnableVerboseLogging` switch.
- Added detailed inventory slot enumeration and slot-to-view mapping diagnostics.
- Added explicit patch target resolution and independent patch-install error reporting.
- Added Camera validation diagnostics without logging every blocked drag operation.
- Added server debug phases for template lookup, slot discovery, slot cloning, and template completion.
- Server clone failures now report a concrete reason; unexpected exceptions include stack traces.
- Added instructions for a separate, filtered server debug log file.
- Documented Fika 3 / SPT 5 compatibility and the Fika Headless UI guard.

# v2.0.3 — SPT 5.0.1

- Fixed the client layout to bind against the actual `CompoundItem.Slots` list, in inventory order.
- Included the native Camera slot even when its runtime name is not `SpecialSlot4`.
- Fixed Camera-slot gating to identify the slot by its runtime name or legacy ID, rather than relying only on `Slot.ID == SpecialSlot4`.
- Added a binding diagnostic that reports missing slot views without compacting later slots into the wrong cells.

# v2.0.2 — SPT 5.0.1

- Removed all TSC-specific code, assumptions, and compatibility documentation.
- Retained F12 `AllowCameraSlot`, default off.
- Kept the requested `SPT_Runtime\user\mods\ExtraSpecialSlots` and `BepInEx\plugins\ExtraSpecialSlots` package structure.