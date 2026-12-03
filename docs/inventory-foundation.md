# Inventory foundation

**Status:** Initial implementation with atomic transfer proposals  
**Target:** Warlords inventory / equipment / unit-composition proving ground

The first code slices establish item definitions, immutable inventory snapshots, capacity accounting, and atomic quantity transfers. Individual item instances (including per-instance durability and identity) remain a separate future requirement; the current model represents fungible quantities of an item definition.

## Ownership

- `ItemDefinition` describes a kind of item: stable identifier, display name, unit mass, unit volume, and semantic tags.
- `InventoryCapacity` defines aggregate mass and volume limits.
- `InventoryState` owns the quantities currently held and derives current and remaining capacity.
- `TryTransferTo` proposes a move between two inventories and returns both resulting snapshots together.
- Equipment attachment points and unit composition consume item definitions; inventory custody remains independent of equipment assignment.

## Invariants

1. Item identifiers and names are required.
2. Unit mass and volume must be positive.
3. Inventory capacity limits must be positive.
4. Stack quantities must be positive.
5. A single inventory cannot silently accept two conflicting definitions with the same item identifier.
6. An add that exceeds mass or volume is rejected with a stable diagnostic code.
7. A transfer requires sufficient source quantity and a distinct destination inventory.
8. Destination capacity and definition conflicts are checked before either resulting snapshot is accepted.
9. A rejected transfer returns the exact original source and destination snapshots; there is no partial mutation.
10. A successful transfer returns a reduced source snapshot and an increased destination snapshot without mutating either input.

All quantities use decimal arithmetic for capacity calculations and integer counts for stack quantities. Ordering is stable by insertion order; tags are normalized, de-duplicated, and ordinally sorted.

## Transfer diagnostics

| Code | Meaning |
|---|---|
| `inventory.item-id.invalid` | The requested item identifier was blank. |
| `inventory.quantity.invalid` | The requested quantity was not positive. |
| `inventory.transfer.same-inventory` | Source and destination are the same snapshot. |
| `inventory.transfer.quantity.insufficient` | The source does not contain the requested quantity. |
| `inventory.transfer.destination.capacity.mass-exceeded` | Destination mass capacity would be exceeded. |
| `inventory.transfer.destination.capacity.volume-exceeded` | Destination volume capacity would be exceeded. |
| `inventory.transfer.destination.item-definition.conflict` | Destination has a conflicting definition for the same identifier. |

Transfers are proposals over immutable snapshots, not immediate side effects. The Experience remains responsible for deciding when to adopt the returned pair as its authoritative state.
