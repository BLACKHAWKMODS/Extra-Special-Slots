# v2.0.0 — SPT 5.0.1

### Compatibility
- Ported the client to Unity 6 / IL2CPP and BepInEx 6.
- Updated server references and metadata to SPT 5.0.1.
- Requires EFT client build `1.3.5.1.48982`.

### Slot behavior
- Keeps the four native SPT 5.0 slots, including the camera slot.
- Adds `SpecialSlot5–6` by default.
- Adds `SpecialSlot7–9` as an optional third row controlled by the BepInEx F12 configuration menu.
- Keeps the optional row visible while it contains items.
- Reserves vertical space so the new row does not overlap the backpack.

### Installation
Install the client and server DLLs using the paths in README.md. For Fika, install the client DLL on player clients only and the server DLL on the backend.