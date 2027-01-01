# v2.0.4 — SPT 5.0.1 TEST BUILD

### Fika
- Designed for the Fika 3 / SPT 5 IL2CPP generation.
- Detects the official `com.fika.headless` plugin and skips UI patches on the headless process.
- Install the server DLL on the Fika backend and client DLL on player clients.

### Diagnostics
- Client: F12 `EnableVerboseLogging` (default true); writes phase-level slot and layout details to `BepInEx/LogOutput.log`.
- Server: one concise INFO summary; detailed phases at Debug level with clone failure reasons and exception stack traces.
- See `LOGGING.md` for a dedicated server diagnostics file configuration.

### Existing options
- `ShowAdditionalRow = false` by default.
- `AllowCameraSlot = false` by default.

### Install
Extract into the SPT installation root. The archive contains `SPT_Runtime/user/mods/ExtraSpecialSlots` and `BepInEx/plugins/ExtraSpecialSlots`.