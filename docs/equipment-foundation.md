# Equipment foundation

**Status:** definition-level and identity-aware attachment assignments implemented

Equipment is modeled separately from item definitions and inventory custody. A slot definition names an attachment point and declares the semantic item tags it accepts. An equipment snapshot records either a definition-level assignment (useful for fungible/catalogue previews) or an identity-aware assignment to one particular `ItemInstance`.

## Current contract

- Slot identifiers and names are required and normalized by trimming whitespace.
- Each slot must declare at least one accepted tag; accepted tags are trimmed, de-duplicated, and ordinally sorted.
- A slot accepts an item when at least one accepted tag is shared by the item's definition.
- Slot identifiers must be unique within an equipment state.
- An occupied slot cannot be silently replaced. The caller must explicitly unequip before equipping another item.
- Definition-level assignments retain the existing `ItemDefinition` API.
- Identity-aware assignments retain an `ItemInstance` reference and its stable instance ID.
- One instance ID cannot be assigned to more than one equipment slot in the same snapshot.
- Definition-level and identity-aware assignments share slot-occupancy rules; neither can overwrite the other.
- Equipping and unequipping produce new immutable snapshots.
- Rejected changes return the exact original snapshot with a stable diagnostic code.
- Equipment state does not own inventory custody, persistent-world ownership, durability, functional modifiers, or visual styling.

## Stable diagnostics

| Code | Meaning |
|---|---|
| `equipment.slot-id.invalid` | Slot identifier was blank. |
| `equipment.slot.not-found` | No slot with the requested identifier exists. |
| `equipment.slot.occupied` | The target slot already has an assignment. |
| `equipment.slot.empty` | The target slot has no assignment to remove. |
| `equipment.item.incompatible` | The item definition has none of the tags accepted by the slot. |
| `equipment.item-instance.already-equipped` | The same individual item instance is already assigned to another slot. |

## Deliberate limits

This first slice uses tag intersection as the only compatibility rule. It does not yet infer handedness, body size, training, ammunition relationships, or unit-specific restrictions. An identity-aware assignment proves only that a particular instance ID is not double-equipped in one equipment snapshot. It does not prove that the Experience owns or possesses that instance.

The consuming Experience must validate inventory custody and decide whether to adopt the resulting equipment snapshot. Persistent-world ownership, finite issuance, transfer history, and anti-duplication policy require a separate authoritative host contract. Do not infer those rules from the presence of an `ItemInstance`.
