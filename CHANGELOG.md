# v2.0.3 — SPT 5.0.1

- Fixed the client layout to bind against the actual `CompoundItem.Slots` list, in inventory order.
- Included the native Camera slot even when its runtime name is not `SpecialSlot4`.
- Fixed Camera-slot gating to identify the slot by its runtime name or legacy ID, rather than relying only on `Slot.ID == SpecialSlot4`.
- Added a binding diagnostic that reports missing slot views without compacting later slots into the wrong cells.
- Kept `SpecialSlot5–6` visible by default and `SpecialSlot7–9` as the optional third row.

# v2.0.2 — SPT 5.0.1

- Removed all TSC-specific code, assumptions, and compatibility documentation.
- Retained F12 `AllowCameraSlot`, default off.
- Kept the requested `SPT_Runtime\user\mods\ExtraSpecialSlots` and `BepInEx\plugins\ExtraSpecialSlots` package structure.

# v2.0.1 — SPT 5.0.1

- Reduced server startup logging to one summary line.
- Corrected the release archive structure.