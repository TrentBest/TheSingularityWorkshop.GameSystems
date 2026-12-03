# Equipment foundation

**Status:** Initial attachment-point implementation  
**Target:** Warlords inventory / equipment / unit-composition proving ground

Equipment is modeled separately from item definitions and inventory custody. A slot definition names an attachment point and declares the semantic item tags it accepts. An equipment snapshot records which item definition is assigned to each slot.

## Current contract

- Slot identifiers and names are required and normalized by trimming whitespace.
- Each slot must declare at least one accepted tag; accepted tags are trimmed, de-duplicated, and ordinally sorted.
- A slot accepts an item when at least one accepted tag is shared by the item definition.
- Slot identifiers must be unique within an equipment state.
- An occupied slot cannot be silently replaced. The caller must explicitly unequip before equipping another item.
- Equipping and unequipping produce new immutable snapshots.
- Rejected changes return the exact original snapshot with a stable diagnostic code.
- Equipment state does not own inventory custody, durability, functional modifiers, or visual styling.

## Stable diagnostics

| Code | Meaning |
|---|---|
| `equipment.slot-id.invalid` | Slot identifier was blank. |
| `equipment.slot.not-found` | No slot with the requested identifier exists. |
| `equipment.slot.occupied` | The target slot already has an assignment. |
| `equipment.slot.empty` | The target slot has no assignment to remove. |
| `equipment.item.incompatible` | The item has none of the tags accepted by the slot. |

## Deliberate limits

This first slice uses tag intersection as the only compatibility rule. It does not yet infer handedness, body size, training, ammunition relationships, ownership, or unit-specific restrictions. Those constraints should be introduced only when the Warlords integration supplies concrete data and acceptance tests.
