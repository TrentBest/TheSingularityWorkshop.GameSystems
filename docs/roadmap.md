# GameSystems Roadmap

## Active: Experience-backed equipment and unit composition

The local custody/loadout foundation is implemented. Inventory holds fungible definition quantities and individually identified instances under one capacity budget. Loadout composes inventory and equipment snapshots and proposes equip/unequip as atomic immutable transitions. Item definitions now also carry optional material identity, maximum durability, and named numeric functional descriptors; individual instances expose bounded current durability and immutable wear proposals. `LoadoutState.TryApplyWear` now adopts a replacement instance into either inventory or equipment atomically, preserving equipped slot identity.

- [x] Define and review the recipe contract and manifest shape.
- [x] Resolve recipe catalog capability requirements and reject missing or ambiguous providers.
- [x] Implement item definitions and stable individual item identity (`ItemInstance`).
- [x] Implement optional material identity and immutable numeric functional-property descriptors.
- [x] Implement optional per-instance durability and immutable wear proposals.
- [x] Implement identity- and definition-checked instance replacement in inventory/equipment.
- [x] Implement atomic loadout wear adoption for carried and equipped instances.
- [x] Include material, durability limit, and functional properties in item-definition identity consistency checks.
- [x] Implement inventory capacity accounting for both stacks and individual instances.
- [x] Implement atomic quantity and instance transfers between inventory snapshots.
- [x] Implement equipment slots, tag compatibility, and identity-aware assignments.
- [x] Prevent an individual instance from being simultaneously held in inventory and equipped.
- [x] Implement atomic equip/unequip proposals with capacity and compatibility rejection semantics.
- [ ] Confirm the concrete Experience fixture and acceptance rules for the planned Warlords vertical slice. The current Experiences repository provides GalacticWar's candidate finite-object identity/provenance design, but its global ownership and transfer rules remain explicitly unresolved; it is not a substitute for a Warlords fixture.
- [ ] Extend compatibility with Experience-backed constraints (handedness, size, training, ammunition) only when concrete fixtures define them.
- [x] Implement the generic unit composition snapshot: identity, role, normalized traits/skills/training identifiers, normalized condition and morale, optional formation membership, and an associated loadout. This is a data contract only; Experience rules remain authoritative.
- [x] Implement loadout proposal preview with before/after inventory mass and volume, equipped-instance identity comparison, and stable rejection diagnostics.
- [ ] Extend preview into richer slot-by-slot compatibility explanations and multi-proposal comparison.
- [ ] Define Experience-owned semantics for material and functional-property descriptors; do not assign universal game effects in GameSystems.
- [ ] Separate functional modifiers from cosmetic styling.
- [ ] Implement derived statistics with provenance.
- [ ] Integrate with an Experience through an Experience-owned adapter.
- [ ] Add deterministic fixtures for valid and invalid compositions.
- [ ] Prove that rejected proposals do not partially mutate state.

## Warlords expansion: Workshop-improved linked realms

The Warlords consumer target includes a linked underground realm that expands the original surface four-kingdom campaign. The underground realm is to have its own territories and realm-exclusive units. Experiences/Warlords owns the realm graph, access/transition rules, recruitment, unit availability, cross-realm movement, balance, and campaign consequences.

GameSystems remains realm-neutral. Surface and underground units should both use the same generic `UnitCompositionState` / `LoadoutState` contracts through an Experience-owned adapter; realm identity and exclusivity stay in Warlords. Do not add underground map, portal, faction, recruitment, or campaign rules to this library.

- [ ] Keep the original surface campaign as the first playable baseline.
- [ ] Define the linked underground realm and its connections in Experiences/Warlords.
- [ ] Define underground-only unit identities and recruitment/access policy in Experiences/Warlords.
- [ ] Prove surface and underground unit mappings against the same GameSystems composition/loadout contracts.
- [ ] Add deterministic Experience fixtures for realm-exclusive units and at least one cross-realm action.
- [ ] Keep realm transitions and campaign adoption authoritative in Warlords; GameSystems returns only bounded mechanics proposals.

See [Warlords consumer boundary](warlords-consumer-boundary.md) for the full ownership and acceptance contract. These are planned Experience features, not current GameSystems capabilities.

## Planned: game-playing / turn-based mechanics

Hermit's checkers match is a practical motivation for this direction. A compact board-game fixture can test whether mechanics are sufficiently explicit for both human interfaces and agents.

- [ ] Define a reusable turn-based action contract.
- [ ] Define deterministic state transitions and replayable action history.
- [ ] Define legal-action enumeration and terminal-state evaluation.
- [ ] Use checkers as a proving fixture only when the equipment/custody slice has a stable Experience-backed foundation.
- [ ] Keep agent strategy separate from authoritative rule validation and action application.

## Expansion rule

Do not implement a recipe family merely because it appears on a list. Add it when an Experience, integration, or deterministic fixture demonstrates a concrete need and acceptance criteria.

## Warlords consumer boundary

The first concrete Warlords domain is being developed in [Experiences PR #63](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/pull/63). It owns territory maps, kingdom turns, recruitment, legal marches, seeded combat, capture, victory, match snapshots, battle events, and the canonical campaign vector. GameSystems must not duplicate those rules.

GameSystems is the reusable mechanics supplier: item definitions/instances, inventory, equipment, loadout composition, and generic unit composition. Future derived-stat provenance remains a GameSystems responsibility only after the contributing mechanics and Experience-owned interpretation are explicitly contracted. An Experience-owned adapter should map Warlords unit state to these generic contracts and decide whether to adopt returned proposals. This is a design boundary, not a completed integration. See [Warlords consumer boundary](warlords-consumer-boundary.md) for source references and the staged proving sequence.
