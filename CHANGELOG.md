# v2.0.2 — SPT 5.0.1

- Removed all TSC-specific code, assumptions, and compatibility documentation.
- Treats `SpecialSlot4` as the vanilla Camera slot supplied by the game.
- Retained F12 `AllowCameraSlot`, default off, to block/allow normal inventory placement into vanilla `SpecialSlot4`.
- Runs the slot-template addition after base-game pocket templates are loaded.
- Continues to add SpecialSlot5-6 by default and SpecialSlot7-9 as the optional third row.

# v2.0.1 — SPT 5.0.1

- Added the default-off Camera slot setting.
- Reduced server startup logging to one summary line.
- Corrected the release archive structure to `SPT_Runtime\user\mods\ExtraSpecialSlots` and `BepInEx\plugins\ExtraSpecialSlots`.

# v2.0.0 — SPT 5.0.1

- Ported the client plugin from Mono/BepInEx 5 to Unity 6 IL2CPP/BepInEx 6.
- Updated the client game references to EFT build `1.3.5.1.48982`.
- Updated server dependencies and compatibility metadata to SPT 5.0.1.
- Added `SpecialSlot5–6` by default and `SpecialSlot7–9` as an optional row.