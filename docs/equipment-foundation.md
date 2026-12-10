# Equipment foundation

**Status:** definition-level and identity-aware assignments plus atomic loadout transitions implemented

Equipment is modeled separately from item definitions and inventory custody. A slot definition names an attachment point and declares the semantic item tags it accepts. An equipment snapshot records either a definition-level assignment (useful for fungible/catalogue previews) or an identity-aware assignment to one particular `ItemInstance`.

## Equipment contract

- Slot identifiers and names are required and normalized by trimming whitespace.
- Each slot must declare at least one accepted tag; accepted tags are trimmed, de-duplicated, and ordinally sorted.
- A slot accepts an item when at least one accepted tag is shared by the item's definition.
- Slot identifiers must be unique within an equipment state.
- An occupied slot cannot be silently replaced. The caller must explicitly unequip before equipping another item.
- Definition-level assignments retain the `ItemDefinition` API.
- Identity-aware assignments retain an `ItemInstance` reference and its stable instance ID.
- One instance ID cannot be assigned to more than one equipment slot in the same snapshot.
- Definition-level and identity-aware assignments share slot-occupancy rules; neither can overwrite the other.
- Equipping, unequipping, and replacing the condition of an identified equipped instance produce new immutable snapshots.
- `TryReplaceInstance` accepts only the same stable instance ID and an equivalent item definition; it preserves the occupied slot.
- Rejected changes return the exact original snapshot with a stable diagnostic code.

## Atomic inventory/equipment loadout

`LoadoutState` composes one `InventoryState` and one `EquipmentState`. `LoadoutPreview` exposes a read-only before/after inspection of equip, unequip, or wear proposals without adopting them:

- Creation rejects an instance ID present in both inventory and equipment.
- `TryEquipFromInventory` removes an identified instance from inventory and assigns that exact instance to a compatible equipment slot.
- `TryUnequipToInventory` removes an identity-aware equipment assignment and returns the same instance to inventory.
- `TryApplyWear` applies a wear proposal to an identified item whether it is carried or equipped; the resulting immutable replacement remains in the same collection/slot.
- Capacity, slot, and compatibility checks are part of the proposal. If any step fails, the original combined loadout is returned unchanged.
- Definition-only assignments are not treated as physical inventory items and cannot be returned to inventory through the instance-aware path.
- The Experience adopts the returned combined snapshot; GameSystems does not mutate the live session.
- `LoadoutPreview.EquipFromInventory`, `UnequipToInventory`, and `ApplyWear` report success or the stable rejection diagnostic, original and proposed snapshots, inventory mass/volume before and after (including deltas), and sorted equipped instance IDs before and after.
- A rejected preview exposes the unchanged original snapshot as its proposal and zero state deltas. The preview collections are defensive read-only snapshots.
- Preview is inspection, not a reservation or commit. The Experience must still validate against its current authoritative state before adoption.

## Stable diagnostics

| Code | Meaning |
|---|---|
| `equipment.slot-id.invalid` | Slot identifier was blank. |
| `equipment.slot.not-found` | No slot with the requested identifier exists. |
| `equipment.slot.occupied` | The target slot already has an assignment. |
| `equipment.slot.empty` | The target slot has no assignment to remove. |
| `equipment.item.incompatible` | The item definition has none of the tags accepted by the slot. |
| `equipment.item-instance.already-equipped` | The same individual item instance is already assigned to another slot. |
| `loadout.inventory.item-instance.not-found` | The requested item instance is not in inventory. |
| `loadout.equipment.item-instance.not-found` | The requested slot has no identity-aware item assignment. |
| `loadout.inventory.capacity.mass-exceeded` | Returning the item would exceed inventory mass capacity. |
| `loadout.inventory.capacity.volume-exceeded` | Returning the item would exceed inventory volume capacity. |

## Deliberate limits

This first slice uses tag intersection as the only compatibility rule. It does not yet infer handedness, body size, training, ammunition relationships, or unit-specific restrictions. Local inventory custody does not establish persistent-world ownership, finite issuance, provenance lineage, or anti-duplication across servers. Those require an authoritative Experience/host contract. Do not infer them from the presence of an `ItemInstance` or a `LoadoutState`.
