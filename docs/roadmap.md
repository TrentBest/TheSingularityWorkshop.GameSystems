# GameSystems Roadmap

## Active: Experience-backed equipment and unit composition

The first local custody/loadout vertical slice is now implemented. Inventory can hold fungible definition quantities and individually identified instances under one capacity budget. `LoadoutState` composes inventory and equipment snapshots and proposes equip/unequip as atomic immutable transitions.

- [x] Define and review the recipe contract and manifest shape.
- [x] Implement item definitions and stable individual item identity (`ItemInstance`).
- [x] Implement inventory capacity accounting for both stacks and individual instances.
- [x] Implement atomic quantity and instance transfers between inventory snapshots.
- [x] Implement equipment slots, tag compatibility, and identity-aware assignments.
- [x] Prevent an individual instance from being simultaneously held in inventory and equipped.
- [x] Implement atomic equip/unequip proposals with capacity and compatibility rejection semantics.
- [ ] Confirm the concrete Experience fixture and acceptance rules for the planned Warlords vertical slice. The current Experiences repository provides GalacticWar's candidate finite-object identity/provenance design, but its global ownership and transfer rules remain explicitly unresolved; it is not a substitute for a Warlords fixture.
- [ ] Extend compatibility with Experience-backed constraints (handedness, size, training, ammunition) only when concrete fixtures define them.
- [ ] Implement unit composition and loadout preview / comparison.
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
