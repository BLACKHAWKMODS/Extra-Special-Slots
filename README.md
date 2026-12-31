# ExtraSpecialSlots v2.0.0 — SPT 5.0.1

Adds two special slots to the four native SPT 5.0 pockets slots, plus an optional third row of three more slots.

## Compatibility

- SPT 5.0.1
- EFT client build `1.3.5.1.48982`
- Unity 6 / IL2CPP
- BepInEx 6 (BepInXDX)
- .NET 10

This is a full client migration from the SPT 4.1 Mono/BepInEx 5 plugin. The old v1.x client DLL is not compatible with SPT 5.0. The client plugin requires the SPT core client module (`com.sptushonka.core`), which provides SPT's `ModulePatch` API.

## Slot layout

SPT 5.0 already includes `SpecialSlot1` through `SpecialSlot4`; the fourth slot is the native camera slot. ExtraSpecialSlots does not create, rename, or change the filters of those four slots.

- `SpecialSlot5` and `SpecialSlot6` are added and displayed by default.
- `SpecialSlot7`, `SpecialSlot8`, and `SpecialSlot9` are added as backing slots for the optional third row.
- The extra slots inherit the existing `SpecialSlot3` filter definition.
- Native slots 1–4 and the camera slot are left untouched.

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

## Optional third row (F12)

The client plugin registers `Layout` → `ShowAdditionalRow` in the BepInEx configuration. It is off by default. When enabled, all nine special slots are shown in a 3 × 3 layout.

The option appears in the F12 Configuration Manager menu when BepInEx Configuration Manager is installed. Without that menu, edit `ShowAdditionalRow` in:

`BepInEx/config/blackhawk.extraspecialslots.client.cfg`

If any slot among `SpecialSlot7–9` contains an item, the third row stays visible even when the option is switched off. This prevents occupied slots from being hidden.

The optional row reserves the required height on the pockets panel. The backpack section is pushed down instead of being covered by the extra row.

## Install layout

```text
BepInEx\plugins\ExtraSpecialSlots\
    BlackHawk-ExtraSpecialSlots.Client.dll

SPT_Runtime\user\mods\ExtraSpecialSlots\
    BlackHawk-ExtraSpecialSlots.Server.dll
```

### Fika

Install the client DLL on normal playing clients only. Keep the server DLL on the SPT backend. Do not install the client DLL on the Fika Headless instance. If the client plugin is accidentally loaded on a process with the official `com.fika.headless` GUID, it skips the UI patch.

## Building

Requires the .NET 10 SDK. The root `nuget.config` maps BepInEx, IL2CPP, Unity and SPT packages to the SP-Tushonka feed.

Build the client:

```powershell
dotnet restore .\client\ExtraSpecialSlots.Client.csproj
dotnet build .\client\ExtraSpecialSlots.Client.csproj -c Release --no-restore
```

Build the server:

```powershell
dotnet restore .\server\ExtraSpecialSlots.csproj
dotnet build .\server\ExtraSpecialSlots.csproj -c Release --no-restore
```

The projects use reference-only NuGet packages; game DLLs and BepInEx runtime files are not copied into the release.

## Upgrade notes

- Remove the old v1.x client DLL before installing v2.0.0.
- Replace the old server DLL with the v2.0.0 server DLL.
- The old server `config.jsonc` / `SpecialSlot4Owner` setting is no longer used. SPT 5.0 owns `SpecialSlot4` as its camera slot, and this mod leaves it alone.
- Existing items in `SpecialSlot4` are not moved or modified.