# Inventory foundation

**Status:** definition stacks, individual item custody, capacity accounting, and atomic transfers implemented

Inventory stores two deliberately distinct forms of content:

- Fungible quantities of an `ItemDefinition`, represented by `InventoryStack`.
- Individually identified objects, represented by `ItemInstance`.

Both forms share the same mass and volume capacity budget. An individual instance retains its stable ID when removed, transferred, and equipped. Instance identity does not itself establish persistent-world ownership or provenance.

## Ownership

- `ItemDefinition` describes a kind of item: stable identifier, display name, unit mass, unit volume, and semantic tags.
- `ItemInstance` identifies one particular item and references its definition. It carries no owner, durability, provenance history, or persistence semantics.
- `InventoryCapacity` defines aggregate mass and volume limits.
- `InventoryState` owns the local quantities and instances currently held and derives current and remaining capacity.
- `TryAddInstance` and `TryRemoveInstance` return immutable inventory snapshots.
- `TryTransferTo` moves a fungible quantity between inventories.
- `TryTransferInstanceTo` moves the exact same identified instance between inventories and returns both resulting snapshots together.
- `LoadoutState` composes Inventory and Equipment snapshots for atomic local equip/unequip proposals.
- The Experience decides whether and when to adopt a returned snapshot as authoritative session state.

## Invariants

1. Item definition identifiers and names are required.
2. Unit mass and volume must be positive.
3. Inventory capacity limits must be positive.
4. Stack quantities must be positive.
5. A single inventory cannot silently accept conflicting definitions with the same item identifier.
6. Instance IDs must be unique within one inventory snapshot.
7. Two instances may share a definition ID but must have distinct instance IDs.
8. Both stacks and individual instances count against aggregate mass and volume capacity.
9. A transfer requires distinct source and destination snapshots.
10. Destination capacity and duplicate-instance conflicts are checked before either transfer result is accepted.
11. A rejected transfer returns the exact original source and destination snapshots; there is no partial mutation.
12. A successful instance transfer preserves the same `ItemInstance` object and ID in the destination snapshot.

All quantities use decimal arithmetic for capacity calculations and integer counts for stack quantities. Ordering is stable by insertion order; tags are normalized, de-duplicated, and ordinally sorted.

## Instance diagnostics

| Code | Meaning |
|---|---|
| `inventory.item-instance.duplicate` | This instance ID is already present in the inventory. |
| `inventory.item-instance-id.invalid` | The requested instance ID was blank. |
| `inventory.item-instance.not-found` | No instance with that ID exists in the inventory. |
| `inventory.transfer.item-instance.not-found` | The source inventory does not contain the requested instance. |
| `inventory.transfer.destination.item-instance.duplicate` | The destination already contains that instance ID. |
| `inventory.transfer.destination.capacity.mass-exceeded` | Destination mass capacity would be exceeded. |
| `inventory.transfer.destination.capacity.volume-exceeded` | Destination volume capacity would be exceeded. |

## Current boundary

This is local inventory custody, not a global ownership registry. It does not mint finite-world issuance, record previous owners, enforce cross-server uniqueness, or decide combat capture/transfer policy. Those belong to an authoritative Experience/host contract. The GalacticWar Experience's candidate identity/provenance design motivates these concerns but explicitly leaves those rules unresolved.

`LoadoutState` composes the inventory and equipment snapshots. It prevents one individual instance from being simultaneously held in inventory and equipped, and returns both new snapshots only when the complete operation succeeds. A failed equip, unequip, or capacity check returns the original loadout unchanged.

Transfers and loadout changes are proposals over immutable snapshots, not immediate side effects. The Experience remains responsible for adopting the accepted result.
