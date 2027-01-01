# v2.0.1 — SPT 5.0.1

- Moved server slot registration to `PostLoad + 2`, after TSC registers `SpecialSlot4`.
- Preserved TSC's Camera/Uplink slot and restored all nine UI positions when TSC is installed.
- Added `AllowCameraSlot` in F12 configuration; it defaults to off and blocks normal inventory placement into `SpecialSlot4`.
- Kept the optional third row at three slots (`SpecialSlot7–9`).
- Reduced server startup logging to one summary line, retaining warnings and errors.
- Corrected the release archive structure to `SPT_Runtime\user\mods\ExtraSpecialSlots` and `BepInEx\plugins\ExtraSpecialSlots`.

# v2.0.0 — SPT 5.0.1

- Ported the client plugin from Mono/BepInEx 5 to Unity 6 IL2CPP/BepInEx 6.
- Updated the client game references to EFT build `1.3.5.1.48982`.
- Updated server dependencies and compatibility metadata to SPT 5.0.1.
- Added `SpecialSlot5–6` by default and `SpecialSlot7–9` as an optional row.