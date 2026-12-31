# v2.0.0 — SPT 5.0.1

- Ported the client plugin from Mono/BepInEx 5 to Unity 6 IL2CPP/BepInEx 6.
- Updated the client game references to EFT build `1.3.5.1.48982`.
- Updated server dependencies and compatibility metadata to SPT 5.0.1.
- Preserved native `SpecialSlot1–4`; the fourth camera slot is no longer created or claimed by this mod.
- Added `SpecialSlot5–6` as the two always-visible extra slots.
- Added `SpecialSlot7–9` as backing slots for the optional third row.
- Added the `ShowAdditionalRow` BepInEx setting for the F12 Configuration Manager.
- Keeps the optional row visible while it contains items.
- Reserves vertical space so the third row does not overlap the backpack.
- Retained cloned `SpecialSlot3` filtering and the Fika Headless client safety guard.

# Previous releases

See the `spt-4.1.7` branch for the SPT 4.1.x v1.x releases.