# GameSystems Roadmap

## Active: Experience-backed equipment and unit composition

The first local custody/loadout vertical slice is now implemented. Inventory can hold fungible definition quantities and individually identified instances under one capacity budget. `LoadoutState` composes inventory and equipment snapshots and proposes equip/unequip as atomic immutable transitions.

- [x] Define and review the recipe contract and manifest shape.
- [x] Resolve recipe catalog capability requirements and reject missing or ambiguous providers.
- [x] Implement item definitions and stable individual item identity (`ItemInstance`).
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
- [ ] Separate functional modifiers from cosmetic styling.
- [ ] Implement derived statistics with provenance.
- [ ] Integrate with an Experience through an Experience-owned adapter.
- [ ] Add deterministic fixtures for valid and invalid compositions.
- [ ] Prove that rejected proposals do not partially mutate state.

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

GameSystems is the reusable mechanics supplier: item definitions/instances, inventory, equipment, loadout composition, and eventually generic unit composition and derived-stat provenance. An Experience-owned adapter should map Warlords unit state to these generic contracts and decide whether to adopt returned proposals. This is a design boundary, not a completed integration. See [Warlords consumer boundary](warlords-consumer-boundary.md) for source references and the staged proving sequence.
