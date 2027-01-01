# ExtraSpecialSlots v2.0.4 — SPT 5.0.1

Adds two special slots to the game's native special slots, with an optional third row of three more slots.

## Compatibility

- SPT 5.0.1
- EFT client build `1.3.5.1.48982`
- Unity 6 / IL2CPP
- BepInEx 6
- .NET 10
- Fika 3.x SPT 5 generation (see the Fika notes below)

The client plugin requires the SPT core client module (`com.sptushonka.core`), which provides SPT's `ModulePatch` API.

## Fika compatibility

This build is designed for the IL2CPP client used by SPT 5 and the Fika 3 generation. The client plugin checks for the official Fika Headless plugin GUID (`com.fika.headless`). If it is running in a Fika Headless process, it logs that detection and skips inventory UI and Camera-slot patches. The server DLL remains a normal SPT server mod and belongs on the Fika backend.

Use the SPT 5 generation of Fika, not the 2.4.x line used for SPT 4.1.x. Project Fika's published 3.0.0 release notes identify the SPT 5.0.0 generation and require Fika Server 3.0.0 / Fika Headless 2.0.0. SPT 5.0.1 itself states that mods made for 5.0.0 are compatible. Project Fika's current `dev-5.0` client and headless project files also target `EscapeFromTushonka.GameLibs` 1.3.5.1, the EFT build line used by SPT 5.0.1. Fika's release notes and development branch are not identical, so treat this as source/API compatibility rather than a claim that every Fika package combination has been runtime-tested.

Recommended install split:

- SPT/Fika backend: `BlackHawk-ExtraSpecialSlots.Server.dll` only.
- Normal player clients: `BlackHawk-ExtraSpecialSlots.Client.dll`.
- Fika Headless: no client DLL is required. If it is installed there accidentally, the plugin detects `com.fika.headless` and skips UI patches.

## Slot layout

The base game provides the native special slots, including its Camera slot. ExtraSpecialSlots leaves native slots untouched and adds:

- `SpecialSlot5` and `SpecialSlot6` — always visible.
- `SpecialSlot7`, `SpecialSlot8`, and `SpecialSlot9` — the optional third row.

The client lays out the actual special-slot objects from the pockets item in their original inventory order. It does not infer the slot list from UI children or assume every native slot name starts with `SpecialSlot`; this keeps the Camera slot in its correct cell.

The server appends only `SpecialSlot5–9` by cloning the existing `SpecialSlot3` filter definition. It does not create, remove, replace, or change the native Camera slot.

Default layout:

```text
1  2  3
4  5  6
```

With the optional row enabled:

```text
1  2  3
4  5  6
7  8  9
```

## F12 options

The options are registered in BepInEx Configuration and are available through the F12 Configuration Manager when installed.

- `ShowAdditionalRow` — off by default. When enabled, displays `SpecialSlot7–9` as the third row. The backpack area reserves the extra height so the row does not overlap it. If any slot in the row contains an item, the row remains visible even after the option is switched off.
- `AllowCameraSlot` — off by default. When off, normal inventory operations cannot place items into the vanilla Camera slot. Enable it to allow normal use of that slot. This does not delete or move an item already stored there.
- `EnableVerboseLogging` — on by default for this diagnostic build. Writes detailed client-side phases and slot/view mappings to `BepInEx/LogOutput.log`. Turn it off after diagnostics if you prefer a shorter log.

Without the Configuration Manager, edit:

`BepInEx/config/blackhawk.extraspecialslots.client.cfg`

## Installation layout

Extract the ZIP into the SPT installation root. The archive intentionally contains these two top-level folders:

```text
SPT_Runtime\user\mods\ExtraSpecialSlots\
    BlackHawk-ExtraSpecialSlots.Server.dll

BepInEx\plugins\ExtraSpecialSlots\
    BlackHawk-ExtraSpecialSlots.Client.dll
```

## Logging and diagnostics

Client diagnostics are written to `BepInEx/LogOutput.log`. Server startup summary, warnings and errors use SPT's standard logger. Detailed server trace messages are emitted at `Debug` level; see [LOGGING.md](LOGGING.md) to create a dedicated `user/logs/extraspecialslots/` file without enabling Debug for the whole server.

The logs include phase names, run IDs, template IDs, source slot information, clone failure reasons, Camera slot identity, slot-to-view mappings, and backpack height reservations. Exceptions include their stack traces.

## Building

Requires the .NET 10 SDK. The root `nuget.config` maps BepInEx, IL2CPP, Unity and SPT packages to the SP-Tushonka feed.

```powershell
dotnet restore .\client\ExtraSpecialSlots.Client.csproj
dotnet build .\client\ExtraSpecialSlots.Client.csproj -c Release --no-restore
dotnet restore .\server\ExtraSpecialSlots.csproj
dotnet build .\server\ExtraSpecialSlots.csproj -c Release --no-restore
```

The projects use reference-only NuGet packages; game DLLs and BepInEx runtime files are not copied into the release. See [TESTING.md](TESTING.md) for the in-game test checklist.