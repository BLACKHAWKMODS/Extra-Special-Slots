# SPT 5.0.1 v2.0.4 test checklist

Install both DLLs from the ZIP into the SPT installation root.

## Fika
- Use the Fika 3 generation built for EFT `1.3.5.1.48982` / SPT 5.x.
- Install the server DLL on the Fika backend and the client DLL on player clients.
- Do not install the client DLL on Fika Headless unless needed for another reason; when present, `com.fika.headless` detection must skip UI patches.
- Check client log for `[ESS][CLIENT][INFO][fika.headless]` on a headless client.

## Server diagnostics
- Standard console should show one `[ESS][SERVER][complete]` INFO summary.
- To see template and per-slot details, configure the dedicated Debug logger described in `LOGGING.md`.
- Check the debug file for `template.lookup`, `template.slots.before`, `slot.added`, and `template.complete`.
- On clone failure, a `[ESS][SERVER][slot.clone]` message should explain the missing reflection member/collection or include the full exception.

## Client diagnostics
- Confirm `[ESS][CLIENT][INFO][bootstrap.complete]` on a normal player client.
- Confirm patch target messages for `SearchableSlotView.CreateSlots` and `Slot.CheckConditions`.
- Open inventory and capture the `inventory.create-slots`, `layout.bind.scan`, and `layout.bindings` messages.
- Confirm 6 slots by default and 9 when `ShowAdditionalRow` is enabled.
- Confirm the Camera slot identity (Name/ID) is present and `AllowCameraSlot` defaults to false.
- Check `layout.backpack-reserve` when enabling the third row.

## Required game checks
- Native slots stay in original order.
- SpecialSlot5-6 show by default; SpecialSlot7-9 show when the optional row is enabled.
- Backpack does not overlap the third row.
- Camera item placement is rejected while `AllowCameraSlot` is off and the game's own filter applies when it is on.
- No items are lost or moved when toggling settings.