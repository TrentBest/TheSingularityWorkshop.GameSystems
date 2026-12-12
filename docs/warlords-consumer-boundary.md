# Warlords consumer boundary

**Purpose:** keep GameSystems' reusable mechanics separate from Warlords' game rules while using a real Experience to validate the abstractions.

## Existing Warlords domain

The first playable Warlords strategy domain is being developed in [Experiences PR #63](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/pull/63), currently an open draft on `feature/warlords-first-playable` at `71b065a045250d4d4200f52f1716e4e0d3a83f06`. It is not merged into Experiences `development`, and the PR description still marks a fresh exact-head validation as outstanding.

The PR's host-independent Warlords domain owns:

- the versioned `four-kingdoms/1` map and its territory graph;
- kingdom turns, strongholds, garrisons, recruitment, legal marches, seeded combat, capture, and victory;
- the `warlords-four-kingdoms/1` rules identity and `combat.xorshift32-d6/v1` deterministic combat stream;
- immutable match snapshots and ordered Warlords battle events;
- the Experiences-owned golden campaign vector `experiences/Warlords/vectors/four-kingdoms-opening-seed-17.json`.

These are Warlords/Experience semantics. GameSystems must not reproduce them as a second map, turn, combat, territory, or campaign engine.

## GameSystems authority

GameSystems owns reusable mechanics that a Warlords unit or another Experience may compose:

- item definitions and individual item identity;
- fungible inventory quantities, local custody, capacity accounting, and transfer proposals;
- equipment attachment points, compatibility, and definition- or instance-level assignments;
- atomic local inventory/equipment loadout proposals;
- generic `UnitCompositionState` snapshots; future functional modifiers and derived-stat provenance once their contracts are established.

The current code implements inventory stacks and identified instances, shared mass/volume capacity, inventory transfers, tag-intersection equipment compatibility, identity-aware assignments, and atomic equip/unequip proposals. `ItemDefinition` supports optional material identity, maximum durability, and immutable named decimal functional-property descriptors. `ItemInstance` supports bounded current durability and immutable wear proposals; `LoadoutState.TryApplyWear` atomically adopts a replacement into carried inventory or equipped state while preserving item identity and slot. These are descriptive mechanics only: universal material effects, property-to-stat interpretation, repair/breakage policy, ownership, and provenance history are not implemented. Equipment compatibility currently uses accepted-tag intersection only.

## Adoption boundary

The intended dependency direction is one-way:

1. Experiences defines Warlords unit identities, roles, kingdom/campaign rules, and any Warlords-specific balance or policy.
2. GameSystems supplies reusable composition, inventory, equipment, validation, and derived-value contracts.
3. An Experience-owned adapter maps Warlords unit state to the generic GameSystems contracts and returns explicit proposals.
4. Experiences decides whether an accepted proposal becomes authoritative campaign/session state.
5. Deterministic tests prove the adapter and both domains' invariants without copying Warlords rules into GameSystems.

A Warlords unit may compose identity, role, traits, skills/training, condition, morale, formation membership, inventory, and equipment through the implemented generic `UnitCompositionState` and `LoadoutState` snapshots. Its weapon/armor/ammunition compatibility and derived combat contributions must remain explainable. Cosmetic styling must not change functional statistics. The consuming Experience remains authoritative for whether a unit exists, what it may do in the campaign, and whether a proposed state is adopted.

This is an intended integration boundary, not an implemented GameSystems-to-Experiences runtime integration. Do not add an Experiences dependency to the GameSystems library.

## Workshop-improved Warlords: linked surface and underground realms

The intended expanded Warlords Experience is not a cosmetic variant of the first playable. It adds a **linked underground realm** alongside the original surface kingdom campaign. The underground realm has its own territories and realm-exclusive units. It is a distinct strategic layer connected to the surface campaign, not a second unrelated match and not a shared recruitment pool by default.

**Authority stays with Experiences/Warlords.** Warlords defines the realm graph, entrances/connections, access and transition rules, territory ownership, unit availability, recruitment, movement between realms, campaign consequences, balance, and any victory implications. The initial four-kingdom surface map remains the foundation; the underground layer expands that campaign rather than replacing it.

**GameSystems' reusable contribution:** each surface or underground unit can be represented through the same generic `UnitCompositionState` and `LoadoutState` contracts. The Experience supplies stable unit identity and role, then maps realm-specific unit definitions, traits, training, condition, morale, and loadout into the generic snapshot. Distinct unit identities and Experience-owned definitions preserve realm exclusivity. GameSystems must not add a Warlords `Realm`, underground map, entrance, faction, recruitment, or campaign policy to its generic mechanics model.

The adapter and its tests should prove:
- surface and underground units both map to the same generic composition contract;
- realm-exclusive units retain distinct stable identities and cannot be silently treated as surface recruitment options;
- equipment, carried inventory, and loadout proposals remain local to the unit snapshot unless Warlords explicitly defines a transfer rule;
- an accepted loadout/composition proposal is still only a proposal until Warlords validates and adopts it;
- a realm transition is a Warlords campaign action, not an inventory transfer or GameSystems state mutation;
- deterministic fixtures cover both realms and at least one cross-realm connection without duplicating campaign rules in GameSystems.

This is a product-direction and integration acceptance note, not a claim that the underground realm or its adapter is implemented. The current GameSystems unit snapshot has no realm field by design: realm membership is campaign context owned by Warlords.

## First proving sequence

1. Define a concrete Warlords unit fixture in the Experience that consumes GameSystems without moving Warlords rules into GameSystems.
2. Inspect the unit's carried and equipped items by stable local instance identity.
3. Preview and compare equip/remove proposals against explicit attachment constraints.
4. Reject invalid proposals without partial mutation.
5. Trace every derived functional value to the contributing item, modifier, and policy.
6. Keep visual styling independent from functional state.
7. Have the Experience explicitly adopt a validated proposal.
8. Keep AI authoring-time: Hermit may help inspect and propose a composition, but the materialized composition and runtime behavior must work deterministically without an AI model or service.

## Cross-repository evidence

- [Experiences Warlords PR #63](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/pull/63) — open draft; candidate implementation and golden vector, not yet merged or exact-head verified.
- [Experiences Warlords game rules](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/feature/warlords-first-playable/src/Warlords/WarlordsGame.cs)
- [Experiences Warlords map](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/feature/warlords-first-playable/src/Warlords/WarlordsMap.cs)
- [Experiences opening golden vector](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/feature/warlords-first-playable/experiences/Warlords/vectors/four-kingdoms-opening-seed-17.json)
- [Experiences Warlords golden-vector request #68](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/68)
- [GameSystems recipe contract](recipe-contract.md)
- [GameSystems roadmap](roadmap.md)
