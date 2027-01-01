# SPT 5.0.1 v2.0.2 test checklist

Install the client and server DLLs from the ZIP into the SPT installation root.

## Server startup

- The mod should print one concise summary line.
- The summary reports how many SpecialSlot5-9 entries were added and whether the vanilla Camera SpecialSlot4 was found.
- No per-slot INFO messages should appear. Warnings/errors only appear if a template or slot cannot be processed.

## Inventory layout

1. Open the inventory.
2. Confirm native SpecialSlot1-4 appear, with SpecialSlot4 being the vanilla Camera slot.
3. Confirm SpecialSlot5-6 appear as the first two mod-added slots.
4. Enable Layout -> ShowAdditionalRow and confirm SpecialSlot7-9 appear as three slots on the third row.
5. Confirm the backpack is pushed down and not covered by the third row.

## F12 settings

- `ShowAdditionalRow`: defaults to `false`; enabling it reveals SpecialSlot7-9.
- `AllowCameraSlot`: defaults to `false`; while false, normal inventory operations must reject placing items into vanilla SpecialSlot4. Enabling it allows use of the Camera slot.
- Existing items should not be deleted or moved by toggling either setting.

## Camera slot rule

With `AllowCameraSlot` disabled, attempt to place an item into the vanilla Camera slot SpecialSlot4. The operation must be rejected by normal inventory slot validation. Enable the option and repeat; the base game's own item filter should determine which items it accepts.

## Fika

Install the client DLL on player clients only. Keep the server DLL on the backend; the client plugin should skip UI patching on the Fika Headless process.