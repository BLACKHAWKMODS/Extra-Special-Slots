# v2.0.3 — SPT 5.0.1 TEST BUILD

### Fixes
- Layout uses the real inventory slot list, not the current UI child list.
- Native Camera slot is included even if its slot name is not `SpecialSlot4`.
- Camera disable option identifies the Camera slot by runtime name or legacy ID.
- Missing slot views retain their intended grid cells and are reported in one diagnostic.

### Configuration
- `ShowAdditionalRow = false` by default.
- `AllowCameraSlot = false` by default.

### Install
Extract into the SPT installation root. The archive contains `SPT_Runtime/user/mods/ExtraSpecialSlots` and `BepInEx/plugins/ExtraSpecialSlots`.