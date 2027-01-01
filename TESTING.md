# SPT 5.0.1 v2.0.3 test checklist

Install both DLLs from the ZIP into the SPT installation root.

## Expected startup diagnostics

- Server prints one summary line with added slot count and whether the vanilla Camera slot was found.
- Client logs the Camera slot's runtime name and ID once when the pockets view is created.
- Client reports the number of views bound to the actual inventory slot list; any missing view is named, and later slots must not shift into its position.

## Inventory layout

1. Open the inventory.
2. Confirm every native special slot appears in its original inventory order, including Camera.
3. Confirm SpecialSlot5 and SpecialSlot6 are visible by default.
4. Enable Layout -> ShowAdditionalRow and confirm all three slots SpecialSlot7, SpecialSlot8 and SpecialSlot9 appear.
5. Confirm the backpack is pushed down and not covered by the third row.

## F12

- `ShowAdditionalRow` defaults to false; when enabled, shows SpecialSlot7-9.
- `AllowCameraSlot` defaults to false; while false, normal inventory placement into the native Camera slot must be rejected. When enabled, the game's own item filter should still apply.
- Existing items must not be deleted or moved by toggling either option.