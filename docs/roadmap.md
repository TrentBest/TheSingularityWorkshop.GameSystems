# GameSystems Roadmap

## Active: Warlords equipment vertical slice

- [ ] Define and review the recipe contract and manifest shape.
- [ ] Implement item definitions and item instances.
- [ ] Implement inventory ownership and capacity invariants.
- [x] Implement atomic inventory quantity transfers with paired-snapshot rejection semantics.
- [x] Implement equipment slots / attachment points and tag compatibility rules.
- [ ] Extend compatibility with Warlords-backed constraints (handedness, size, training, ammunition) only when concrete fixtures define them.
- [ ] Implement unit composition and loadout preview / comparison.
- [ ] Separate functional modifiers from cosmetic styling.
- [ ] Implement derived statistics with provenance.
- [ ] Integrate with Warlords through an Experience-owned adapter.
- [ ] Add deterministic fixtures for valid and invalid loadouts.
- [ ] Prove that rejected proposals do not partially mutate state.

## Planned: game-playing / turn-based mechanics

Hermit's checkers match is a practical motivation for this direction. A compact board-game fixture can test whether mechanics are sufficiently explicit for both human interfaces and agents.

- [ ] Define a reusable turn-based action contract.
- [ ] Define deterministic state transitions and replayable action history.
- [ ] Define legal-action enumeration and terminal-state evaluation.
- [ ] Use checkers as a proving fixture only when the Warlords slice has a stable foundation.
- [ ] Keep agent strategy separate from authoritative rule validation and action application.

## Expansion rule

Do not implement a recipe family merely because it appears on a list. Add it when an Experience, integration, or deterministic fixture demonstrates a concrete need and acceptance criteria.
