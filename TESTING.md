# SPT 5.0.1 v2.0.1 test checklist

Install the client and server DLLs from the ZIP into the SPT installation root.

## Server startup

- With the standard and Unheard pockets templates present, the mod should print one concise summary line.
- The summary should report five added slots for each pockets template, and should report TSC SpecialSlot4 as preserved when TSC is installed.
- There should be no per-slot INFO messages. Warnings/errors only appear if a template or slot cannot be processed.

## Inventory layout

With TSC installed:

1. Open the inventory.
2. Confirm SpecialSlot1-3 are on the first row.
3. Confirm TSC's Camera/Uplink SpecialSlot4 is first on the second row, followed by SpecialSlot5-6.
4. Confirm SpecialSlot7-9 are all present when Layout -> ShowAdditionalRow is enabled.
5. Confirm the backpack is pushed down and not covered by the third row.

Without TSC, the mod should still add SpecialSlot5-9 and should not create or claim SpecialSlot4.

## F12 settings

- `ShowAdditionalRow`: defaults to `false`; enabling it reveals the three slots SpecialSlot7-9.
- `AllowCameraSlot`: defaults to `false`; while false, normal inventory operations must reject placing an item into SpecialSlot4. Enabling it allows the TSC Camera/Uplink slot to be used.
- Existing items should not be deleted or moved by toggling either setting.

## Camera slot rule

With `AllowCameraSlot` disabled, attempt to drag a TSC Uplink item to SpecialSlot4. The operation must be rejected by the normal inventory slot validation. Enable the option and repeat; the TSC slot's own item filter should determine which items it accepts.

## Fika

Install the client DLL on player clients only. Keep the server DLL on the backend; the client plugin should skip UI patching on the Fika Headless process.
