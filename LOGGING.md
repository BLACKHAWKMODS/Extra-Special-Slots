# ExtraSpecialSlots diagnostics

ExtraSpecialSlots v2.0.4 keeps normal server console output short. It writes one server INFO summary, while detailed server tracing is emitted at SPT `Debug` level. Client verbose diagnostics are enabled from the F12 configuration.

## Client log

On a player client, open:

`BepInEx/LogOutput.log`

In F12 → ExtraSpecialSlots → Diagnostics:

- `EnableVerboseLogging = true` (default): writes startup checks, installed patch targets, detected Fika plugins, full pocket slot identities, slot-to-view mapping, optional row changes, and backpack reservations.
- `EnableVerboseLogging = false`: keeps essential INFO, warnings, and errors but suppresses detailed diagnostics.

Every client message is tagged `[ESS][CLIENT]` and has a phase such as `bootstrap`, `patch.inventory`, `inventory.create-slots`, `layout.bind.scan`, `camera.validation`, or `layout.backpack-reserve`.

## Server debug log (recommended)

SPT's default `sptLogger.json` uses Information level. The mod's concise startup summary, warnings, and errors appear in the normal SPT log. To capture detailed debug phases without enabling Debug for every SPT subsystem, add the following object to the existing `loggers` array in the `sptLogger.json` loaded by `SPT.Server.exe`. Do not replace the rest of the file.

```json
{
  "type": "File",
  "logLevel": "Debug",
  "format": "[%date% %time%][%level%][%logger%] %message%",
  "filePath": "./user/logs/extraspecialslots/",
  "filePattern": "ExtraSpecialSlots%DATE%.log",
  "maxFileSizeMB": 10,
  "maxRollingFiles": 7,
  "filters": [
    {
      "type": "Include",
      "name": "BlackHawk.ExtraSpecialSlots.ExtraSpecialSlotsPreload",
      "matchingType": "Literal"
    }
  ]
}
```

After adding this object, restart the SPT backend. Detailed server logs will be written under:

`SPT_Runtime/user/logs/extraspecialslots/`

The server messages use `[ESS][SERVER]` tags and phases including `startup`, `template.lookup`, `template.slots.before`, `template.source`, `slot.exists`, `slot.added`, `template.complete`, and `complete`. Slot-clone failures include a concrete reflection/collection reason; unexpected exceptions include the full exception and stack trace.

## What to send when reporting a problem

1. `BepInEx/LogOutput.log` from the player client, with `EnableVerboseLogging = true`.
2. The newest `ExtraSpecialSlots%DATE%.log` server debug file, if the dedicated logger is configured.
3. The server's normal SPT log if a warning/error appears before the dedicated logger is configured.
4. A screenshot of the inventory showing the incorrect layout.

Keep the log from the same launch/session as the screenshot. The `run` value in server diagnostics helps correlate template processing messages.