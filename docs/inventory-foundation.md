# Inventory foundation

**Status:** Initial implementation  
**Target:** Warlords inventory / equipment / unit-composition proving ground

The first code slice establishes item definitions and immutable inventory snapshots. It deliberately does not yet implement equipment slots, unit ownership, item instances with individual durability, currencies, crafting, or presentation.

## Ownership

- `ItemDefinition` describes a kind of item: stable identifier, display name, unit mass, unit volume, and semantic tags.
- `InventoryCapacity` defines aggregate mass and volume limits.
- `InventoryState` owns the quantities currently held and derives current and remaining capacity.
- Equipment attachment points and unit composition will consume this foundation in later slices.

## Invariants

1. Item identifiers and names are required.
2. Unit mass and volume must be positive.
3. Inventory capacity limits must be positive.
4. Stack quantities must be positive.
5. A single inventory cannot silently accept two conflicting definitions with the same item identifier.
6. An add that exceeds mass or volume is rejected with a stable diagnostic code.
7. Rejected adds return the exact original inventory snapshot; there is no partial mutation.
8. Successful adds produce a new snapshot and do not mutate the prior snapshot.

All quantities use decimal arithmetic for deterministic capacity calculations. Ordering is stable by insertion order; tags are normalized, de-duplicated, and ordinally sorted.
