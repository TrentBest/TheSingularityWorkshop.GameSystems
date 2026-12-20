# TheSingularityWorkshop.GameSystems

Reusable, composable game-mechanics recipes for the Singularity Workshop.

GameSystems is a **recipe library**, not a genre catalogue and not a home for one Experience's world-specific rules. It defines mechanics, their contracts, validation rules, and composition points. Experiences adopt and configure those recipes while retaining authority over their worlds, balance, narrative, and final compositions.

## Design principles

- **Explicit contracts:** every recipe declares what it provides, requires, owns, accepts, and emits.
- **Deterministic runtime:** adopted mechanics execute predictably without requiring an AI service.
- **Explainable outcomes:** validation failures, derived values, and state transitions expose their causes.
- **Composable, not monolithic:** recipes can be combined through declared interfaces and constraints.
- **Host authority:** discovery and proposal do not grant permission to mutate an Experience.
- **Presentation is separate:** Renderer and Visualization consume state and presentation hints; they do not own game rules.

## First proving ground: Warlords

The first vertical slice is Inventory + Equipment + Unit Composition:

- inspect a unit and every carried or equipped item;
- model item identity, material identity, mass, volume, optional durability, semantic tags, and named numeric functional properties;
- declare attachment points and compatibility constraints;
- compose weapons, armor, shields, ammunition, accessories, and tools into loadouts;
- keep visual styling separate from functional effects;
- derive statistics with a traceable provenance record;
- preview, compare, and validate before committing;
- integrate with deterministic combat rules.

The first implementation foundation exists under [src/SingularityWorkshop.GameSystems](src/SingularityWorkshop.GameSystems). It currently implements validated item definitions, fungible stacks, individually identified item instances, shared mass/volume capacity, immutable inventory and equipment snapshots, atomic inventory transfers, immutable wear proposals, atomic carried/equipped condition replacement through `LoadoutState.TryApplyWear`, atomic loadout equip/unequip proposals, and a generic immutable [unit composition snapshot](docs/unit-composition-foundation.md).

Item definitions can carry optional material identity, maximum durability, and immutable numeric functional descriptors. Individually identified items carry current durability and can propose wear as a replacement snapshot that preserves identity. These are deliberately descriptive mechanics contracts: GameSystems does not decide material simulation, stat effects, repair policy, breakage consequences, or Experience adoption.

The implementation and its limits are described in the [inventory foundation](docs/inventory-foundation.md), [equipment foundation](docs/equipment-foundation.md), [unit composition foundation](docs/unit-composition-foundation.md), and [implementation roadmap](docs/roadmap.md), with focused tests under [tests](tests/SingularityWorkshop.GameSystems.Tests).

The [recipe contract](docs/recipe-contract.md) has a machine-readable [JSON Schema](contracts/recipe-manifest.schema.json), a .NET structural validator, a semantic catalog resolver for capability requirements, and checked-in [Inventory](recipes/inventory.recipe.json), [Equipment](recipes/equipment.recipe.json), [Loadout](recipes/loadout.recipe.json), [Unit Composition](recipes/unit-composition.recipe.json), and the experimental [Rail Operations](recipes/rail-operations.recipe.json) manifest. The [Warlords consumer boundary](docs/warlords-consumer-boundary.md) keeps Experiences-owned campaign rules separate from reusable GameSystems mechanics. The experimental [Rail Operations foundation](docs/railway-operations-foundation.md) records the first executable topology, exclusive block reservation, and freight-custody contracts for the Model Railway Experience, including explicit non-goals.

## Learning to play: a future proving ground

Hermit's recent checkers win over its human opponent is a useful signal for the wider system: game-playing agents need mechanics they can inspect and reason about, not hidden rules.

A future turn-based / board-game recipe family can formalize board state, legal-action generation, turn ownership, move application, terminal conditions, and replayable match histories. Checkers is a compact candidate fixture for proving those contracts. This is a planned direction, **not** a replacement for the current Warlords implementation priority. Agent reasoning remains outside the deterministic rules engine; the engine validates and applies actions.

## Ecosystem boundaries

- **GameSystems:** reusable mechanics, recipe manifests, validation contracts, and deterministic fixtures.
- **Experiences:** world-specific rules, balance, narrative, and authoritative composition (including Warlords).
- **FSM_COS:** compute/runtime composition of MicroBundles.
- **FSM_Execution:** execution models and orchestration.
- **Workshop / Hermit:** editor-time discovery, inspection, proposal, and approved adoption workflows.
- **GrammarAi / ProtocolAi / CommandAi / HeadlessAi:** explicit vocabulary, message, command, and reasoning contracts.
- **CiAi / Gauntlet:** trusted contract checks, invariant tests, and evaluation evidence.
- **Renderer / Visualization:** presentation of state without ownership of mechanics.

## Repository workflow

- `development` is the active work branch.
- `master` remains release-aligned.
- Keep exactly those two branches.
- No publishing, release, merge, deployment, or branch deletion without explicit authorization.
- Do not add ROMs, BIOS, firmware, copyrighted game assets, or other unlicensed third-party material.

## Current focus

Complete the Experience-backed Warlords Inventory + Equipment + Unit Composition slice in small, deterministic, testable increments. Next implementation gaps include functional-versus-cosmetic modifiers, derived-stat provenance, richer compatibility explanations, and an Experience-owned adoption adapter. Expand recipe families only when a real Experience or proving fixture demonstrates the need. The Model Railway Experience now provides a concrete consumer for Rail Operations; the recipe remains contract-only until its deterministic executable behaviors are implemented and tested.

## Playfield Gate

The [GameSystems Playfield Gate](site/index.html) is an experience-first teaching destination: an optional portal threshold, an original spatial teaching scene, and source-linked mechanic dossiers. Browser interactions are explicitly illustrative fixtures; they do not execute this C# library or claim to be a live Renderer/Experience integration.

The [Pages workflow](.github/workflows/pages.yml) tests the exact source revision, stamps its evidence manifest, validates the site, and uploads a review artifact. It does **not** deploy Pages. Publication remains a separate, human-approved action.
