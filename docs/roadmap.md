# GameSystems Roadmap

## Active: identity-aware equipment and inventory custody

The first identity-aware equipment slice is now implemented. It introduces a stable `ItemInstance` identity distinct from its shared `ItemDefinition`, and allows Equipment to assign that particular instance to one attachment point without allowing the same instance ID to occupy a second slot in the same snapshot.

- [x] Define and review the recipe contract and manifest shape.
- [x] Implement item definitions.
- [x] Introduce stable individual item identity (`ItemInstance`).
- [x] Support identity-aware equipment assignments with duplicate-instance rejection.
- [x] Preserve definition-level equipment assignment for catalogue/fungible previews.
- [x] Implement inventory capacity invariants for fungible quantities.
- [x] Implement atomic inventory quantity transfers with paired-snapshot rejection semantics.
- [x] Implement equipment slots / attachment points and tag compatibility rules.
- [ ] Implement instance-aware inventory custody and capacity accounting.
- [ ] Define atomic equip/unequip transactions that reconcile inventory custody and equipment snapshots.
- [ ] Confirm the concrete Experience fixture and acceptance rules for the planned Warlords vertical slice. The current Experiences repository provides GalacticWar's candidate finite-object identity/provenance design, but its ownership and transfer rules remain explicitly unresolved; it is not a substitute for a Warlords fixture.
- [ ] Extend compatibility with Experience-backed constraints (handedness, size, training, ammunition) only when concrete fixtures define them.
- [ ] Implement unit composition and loadout preview / comparison.
- [ ] Separate functional modifiers from cosmetic styling.
- [ ] Implement derived statistics with provenance.
- [ ] Integrate with an Experience through an Experience-owned adapter.
- [ ] Add deterministic fixtures for valid and invalid loadouts.
- [ ] Prove that rejected proposals do not partially mutate state.

## Planned: game-playing / turn-based mechanics

Hermit's checkers match is a practical motivation for this direction. A compact board-game fixture can test whether mechanics are sufficiently explicit for both human interfaces and agents.

- [ ] Define a reusable turn-based action contract.
- [ ] Define deterministic state transitions and replayable action history.
- [ ] Define legal-action enumeration and terminal-state evaluation.
- [ ] Use checkers as a proving fixture only when the equipment/custody slice has a stable foundation.
- [ ] Keep agent strategy separate from authoritative rule validation and action application.

## Expansion rule

Do not implement a recipe family merely because it appears on a list. Add it when an Experience, integration, or deterministic fixture demonstrates a concrete need and acceptance criteria.
