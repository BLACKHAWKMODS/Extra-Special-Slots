# v2.0.1 — SPT 5.0.1 TEST BUILD

### Fixes
- Server slot registration now runs after TSC's SpecialSlot4 Camera/Uplink registration.
- Optional third row contains SpecialSlot7, SpecialSlot8 and SpecialSlot9.
- Added F12 option `AllowCameraSlot`, default `false`.
- Reduced server startup logging.
- Corrected the ZIP's SPT_Runtime and BepInEx folder layout.

### Configuration
- `ShowAdditionalRow = false` by default.
- `AllowCameraSlot = false` by default.

### Install
Extract into the SPT installation root. The archive contains `SPT_Runtime/user/mods/ExtraSpecialSlots` and `BepInEx/plugins/ExtraSpecialSlots`.