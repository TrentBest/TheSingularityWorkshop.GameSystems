# Inventory foundation

**Status:** definition stacks, identified item custody, shared capacity accounting, atomic transfers, item material/functional metadata, and atomic loadout condition transitions implemented

Inventory stores two deliberately distinct forms of content:

- Fungible quantities of an `ItemDefinition`, represented by `InventoryStack`.
- Individually identified objects, represented by `ItemInstance`.

Both forms share the same mass and volume capacity budget. An individual instance retains its stable ID when removed, transferred, and equipped.

## Item definition and instance

- `ItemDefinition` describes a kind of item: stable identifier, display name, unit mass, unit volume, semantic tags, optional material identifier, optional maximum durability, and immutable named decimal functional properties.
- Material identifiers and functional property values are descriptive inputs. GameSystems does not decide that a material changes damage, armor, resistance, or any other game outcome; those semantics belong to an Experience-owned rule.
- `ItemInstance` identifies one particular item and references its definition. When durability is configured, each instance begins at the definition's maximum durability unless an explicit current value is supplied.
- `TryApplyWear` returns a replacement immutable instance with the same stable identity and reduced durability. Wear clamps at zero. It rejects non-positive wear and definitions that do not track durability.
- `InventoryState.TryReplaceInstance` adopts a replacement only when the stable ID and complete item definition match the existing instance.
- `LoadoutState.TryApplyWear` composes the wear proposal with an inventory or equipment replacement, preserving the equipment slot when the item is equipped. Rejection returns the exact original loadout.
- Durability is condition data, not repair policy, ownership, provenance history, or persistence. The Experience decides when to adopt the returned loadout and how condition affects its own rules.

## Ownership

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
3. Optional maximum durability must be positive; current instance durability is bounded by zero and that maximum.
4. Functional property identifiers are nonblank and unique within a definition; values use decimal arithmetic and are exposed read-only.
5. Inventory capacity limits must be positive.
6. Stack quantities must be positive.
7. A single inventory cannot silently accept conflicting definitions with the same item identifier; material, durability limit, and functional properties participate in definition equivalence.
8. Instance IDs must be unique within one inventory snapshot.
9. Both stacks and individual instances count against aggregate mass and volume capacity.
10. A rejected transfer returns the exact original source and destination snapshots; there is no partial mutation.
11. A successful instance transfer preserves the same `ItemInstance` reference and ID in the destination snapshot.
12. A wear proposal preserves the instance ID, returns a new instance, and never mutates the original.

Tags and functional-property keys are normalized and ordinally sorted. Capacity and functional-property calculations use `decimal`.

## Stable durability diagnostics

| Code | Meaning |
|---|---|
| `inventory.item-instance.wear.invalid` | Wear must be greater than zero. |
| `inventory.item-instance.durability.not-tracked` | The item definition has no durability limit. |

## Deliberate limits

This is local inventory custody, not a global ownership registry. It does not mint finite-world issuance, record previous owners, enforce cross-server uniqueness, or decide combat capture/transfer policy. It also does not apply functional properties to derived stats, define material simulation, repair items, or decide breakage consequences. Those require explicit Experience-owned rules and deterministic fixtures.

`LoadoutState` composes inventory and equipment snapshots. It prevents one individual instance from being simultaneously held in inventory and equipped, and returns both new snapshots only when the complete operation succeeds. A failed equip, unequip, or capacity check returns the original loadout unchanged.

Transfers, wear, and loadout changes are proposals over immutable snapshots, not immediate side effects. The Experience remains responsible for adopting the accepted result.
