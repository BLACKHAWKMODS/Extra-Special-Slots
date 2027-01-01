# v2.0.2 — SPT 5.0.1 TEST BUILD

### Changes
- Removed TSC-specific support and assumptions.
- Treats SpecialSlot4 as the vanilla Camera slot.
- F12 `AllowCameraSlot` still defaults to false.
- The mod only adds SpecialSlot5-9.
- Keeps the requested SPT_Runtime and BepInEx install folder structure.

### Configuration
- `ShowAdditionalRow = false` by default.
- `AllowCameraSlot = false` by default.

### Install
Extract into the SPT installation root. The archive contains `SPT_Runtime/user/mods/ExtraSpecialSlots` and `BepInEx/plugins/ExtraSpecialSlots`.