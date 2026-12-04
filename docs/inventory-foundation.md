# Inventory foundation

**Status:** item definitions, immutable quantity snapshots, atomic quantity transfers, and individual item identity primitive

The first code slices establish item definitions, immutable inventory snapshots, capacity accounting, and atomic quantity transfers. `ItemInstance` now gives one individual item a stable identity distinct from its shared `ItemDefinition`. Inventory custody of those instances is not implemented yet; the current `InventoryState` still represents fungible quantities of definitions.

## Ownership

- `ItemDefinition` describes a kind of item: stable identifier, display name, unit mass, unit volume, and semantic tags.
- `ItemInstance` identifies one particular item and references its definition. It deliberately does not assert owner, custodian, durability, provenance history, or persistence.
- `InventoryCapacity` defines aggregate mass and volume limits.
- `InventoryState` owns the quantities currently held and derives current and remaining capacity.
- `TryTransferTo` proposes a move between two quantity inventories and returns both resulting snapshots together.
- Equipment supports both definition-level assignments and identity-aware `ItemInstance` assignments.
- The Experience remains responsible for deciding when to adopt returned snapshots as authoritative state.

## Invariants

1. Item definition identifiers and names are required.
2. Unit mass and volume must be positive.
3. Inventory capacity limits must be positive.
4. Stack quantities must be positive.
5. A single inventory cannot silently accept two conflicting definitions with the same item identifier.
6. An add that exceeds mass or volume is rejected with a stable diagnostic code.
7. A transfer requires sufficient source quantity and a distinct destination inventory.
8. Destination capacity and definition conflicts are checked before either resulting snapshot is accepted.
9. A rejected transfer returns the exact original source and destination snapshots; there is no partial mutation.
10. A successful transfer returns a reduced source snapshot and an increased destination snapshot without mutating either input.
11. An `ItemInstance` requires a nonblank stable instance identifier and a non-null definition.
12. Instance identity is distinct from definition identity; two physical items may share a definition while having different instance IDs.

All quantities use decimal arithmetic for capacity calculations and integer counts for stack quantities. Ordering is stable by insertion order; tags are normalized, de-duplicated, and ordinally sorted.

## Current boundary

Quantity transfers do not yet move or reconcile individual `ItemInstance` values. Equipment's identity-aware path prevents one instance ID from occupying multiple slots in one equipment snapshot, but it does not verify inventory custody. A complete instance-aware loadout transaction must be designed and tested before the Experience can treat inventory and equipment as one atomic state change.

The GalacticWar Experience's candidate identity/provenance design calls for finite individual objects with stable identities and a history of possession, while explicitly leaving ownership and transfer rules unresolved. That is useful evidence for why instance identity matters, not authority to invent global issuance, defeat, capture, or transfer rules in GameSystems.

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

Transfers are proposals over immutable snapshots, not immediate side effects. An instance-aware custody transaction is a separate next milestone.
