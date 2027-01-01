# ExtraSpecialSlots v2.0.3 — SPT 5.0.1

Adds two special slots to the game's native special slots, with an optional third row of three more slots.

## Compatibility

- SPT 5.0.1
- EFT client build `1.3.5.1.48982`
- Unity 6 / IL2CPP
- BepInEx 6 (BepInXDX)
- .NET 10

The client plugin requires the SPT core client module (`com.sptushonka.core`), which provides SPT's `ModulePatch` API.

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

### Fika

Install the client DLL on normal playing clients only. Keep the server DLL on the backend. Do not install the client DLL on the Fika Headless instance; the plugin also detects the official `com.fika.headless` GUID and skips its UI patches there.

## Building

Requires the .NET 10 SDK. The root `nuget.config` maps BepInEx, IL2CPP, Unity and SPT packages to the SP-Tushonka feed.

```powershell
dotnet restore .\client\ExtraSpecialSlots.Client.csproj
dotnet build .\client\ExtraSpecialSlots.Client.csproj -c Release --no-restore
dotnet restore .\server\ExtraSpecialSlots.csproj
dotnet build .\server\ExtraSpecialSlots.csproj -c Release --no-restore
```

The projects use reference-only NuGet packages; game DLLs and BepInEx runtime files are not copied into the release. See [TESTING.md](TESTING.md) for the in-game test checklist.