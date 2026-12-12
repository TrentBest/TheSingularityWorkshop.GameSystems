# StoryBuilder coordination — GameSystems Playfield Gate

**Status:** Coordinated domain boundary; no runtime integration claimed  
**Owner:** The Singularity Workshop GameSystems  
**Working branch:** `development`

## Role in the Workshop

GameSystems is the Workshop's **mechanics foundry**: a reusable library of deterministic game mechanics with inspectable contracts, validation outcomes, and evidence. Its visitor-facing Playfield Gate is the visitor-facing instrument for inspecting those mechanics and their implementation status.

The Playfield Gate is a domain destination in the Workshop story. It is not a StoryBuilder authoring surface, a game-playing Experience, an AnyApp host, or a second source of narrative canon.

## Ownership boundaries

| Concern | Authority | GameSystems relationship |
|---|---|---|
| World canon, characters, places, historical claims, events, chronology, scenes, observer knowledge, continuity, manuscripts and publication editions | StoryBuilder | May be referenced by stable identity when a future Experience integration needs narrative context; GameSystems does not own or duplicate these records. |
| Reusable item definitions and descriptive material/functional metadata, per-instance durability proposals, inventory capacity and quantities, transfer proposals, equipment slots and assignments, compatibility outcomes, generic unit-composition snapshots | GameSystems | Owns these mechanics contracts and their deterministic implementation. |
| Live campaign/session state, Warlords balance and world-specific policies, deciding whether a proposed state change becomes authoritative | The consuming Experience | Configures and adopts GameSystems results through an explicit host-owned boundary. |
| Runtime composition and presentation | FSM_COS and the host/presentation owners | GameSystems supplies domain capability; it does not take over composition, rendering, or host lifecycle. |
| Build/test and publication evidence | Owning repository workflows and CiAi contracts | GameSystems links exact repository-owned evidence; a StoryBuilder narrative entry is not proof of implementation. |

A navigation link between repositories is discoverability, not a package dependency, runtime integration, or shared data contract.

## Current domain facts

The current implementation establishes Inventory and Equipment foundations plus an integrated local-custody/loadout slice:

- **Inventory:** fungible item-definition quantities and individual `ItemInstance` values share mass/volume capacity. Instance add/remove and paired-snapshot transfers preserve stable identity and reject duplicate IDs or capacity overflow without partial mutation.
- **Item identity and condition:** `ItemInstance` assigns a stable ID to one individual item, distinct from its shared `ItemDefinition`. Definitions may include descriptive material identity, maximum durability, and immutable named decimal functional properties. Instances expose bounded current durability and immutable wear proposals; `LoadoutState.TryApplyWear` can atomically replace a carried or equipped instance while preserving its ID and slot. This does not establish global ownership, transfer history, persistence, repair policy, or gameplay effects for material/property values.
- **Equipment:** immutable equipment snapshots, declared attachment slots, tag-intersection compatibility, definition-level assignments, and identity-aware instance assignments. One instance ID cannot occupy multiple slots in the same equipment snapshot.
- **Loadout:** `LoadoutState` composes Inventory and Equipment snapshots. It prevents an instance from being both in inventory and equipped, and provides atomic equip-from-inventory / unequip-to-inventory proposals plus carried/equipped wear adoption. Any rejected step returns the original combined loadout unchanged.
- **Unit composition:** `UnitCompositionState` provides an immutable, realm-neutral unit snapshot containing stable identity, role, normalized traits/skills/training identifiers, normalized condition and morale, optional formation membership, and an associated loadout. It does not interpret those fields or own Experience rules.
- **Recipe catalog:** the stable `singularity.gamesystem-recipe/1.0.0` JSON Schema, .NET structural validator, Inventory / Equipment / Loadout / Unit Composition manifests, and `RecipeCatalogResolver` now describe and cross-check the implemented recipe catalog. The resolver detects duplicate recipe identities, missing required capabilities, and ambiguous providers, returning a deterministic map for uniquely provided capabilities. It does not prove command-to-code correspondence or authorize Experience adoption. See [recipe contract](recipe-contract.md), [schema](../contracts/recipe-manifest.schema.json), [manifest validator](../src/SingularityWorkshop.GameSystems/Recipes/RecipeManifestValidator.cs), and [catalog resolver](../src/SingularityWorkshop.GameSystems/Recipes/RecipeCatalogResolver.cs).

The current model does not yet provide persistent-world ownership, finite issuance, global provenance lineage, Warlords-specific handedness/size/training/ammunition constraints, functional-versus-cosmetic modifier separation, derived-stat provenance, or a StoryBuilder adapter. The Experiences repository's GalacticWar candidate design motivates unique item identity and provenance lineage but explicitly leaves global ownership and transfer rules unresolved. These gaps remain roadmap work and must not be presented as implemented.

## Future Experience handshake

The intended boundary is deliberately one-way in authority:

1. An Experience owns the campaign/session and supplies the relevant world-specific configuration and current authoritative state.
2. It asks GameSystems to validate or preview a bounded mechanics proposal.
3. GameSystems returns immutable proposed snapshots and structured diagnostics; it does not commit the Experience's live state.
4. The Experience decides whether and when to adopt the accepted result.
5. If that adoption produces a narrative event worth recording, a StoryBuilder-facing adapter may translate the accepted outcome into a **proposed** StoryBuilder event with source/provenance references.
6. StoryBuilder applies its own review, canon, chronology, observer-knowledge, and continuity rules. A mechanics result does not automatically become accepted canon, and a StoryBuilder event does not replace authoritative game state.

This is a design boundary, not an implemented integration. No direct GameSystems-to-StoryBuilder project dependency is proposed. Any future adapter belongs at an explicit Experience/integration boundary and must be backed by a concrete use case, stable identifiers, deterministic fixtures, and tests.

## Playfield Gate narrative and navigation

The Playfield Gate is a consent-led arrival threshold followed by an opt-in introductory cinematic and a first-person CSS 3D Mechanics Keep. Visitors can move with WASD / arrow keys, engage mouse look, inspect four stations, and use touch controls. The stations teach item custody/condition, unit composition, loadout proposals, and Experience adoption. The loadout experiment and all station interactions are explicitly educational fixtures; they do not execute the C# runtime. Its proof ledger links the real implementation, focused tests, exact CI and artifact-validation runs, and this shared coordination issue. Warlords is the priority proving customer, but its campaign rules and local playable board remain owned by Experiences.

The StoryBuilder Archive is the shared narrative orientation and continuity destination. The Field Station links to it as a neighboring Workshop institution and to StoryBuilder issue #21 as the coordination record. The canonical visitor map remains StoryBuilder-owned; GameSystems contributes its owner-validated destination description rather than maintaining a competing ecosystem map.

## Evidence and source references

- [StoryBuilder ecosystem narrative charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md)
- [StoryBuilder coordination issue #21](https://github.com/TrentBest/StoryBuilder/issues/21)
- [StoryBuilder domain contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/STORY_DOMAIN_CONTRACT.md)
- [GameSystems recipe contract](recipe-contract.md)
- [Warlords consumer boundary](warlords-consumer-boundary.md) — Experiences owns Warlords campaign rules; GameSystems supplies reusable unit inventory/equipment mechanics.
- [GameSystems roadmap](roadmap.md)
- [Inventory foundation](inventory-foundation.md)
- [Equipment foundation](equipment-foundation.md)
- [Previous exact-head GameSystems CI run #47728092015 — 42/42 tests passed at bc61574369fabf48b52d2bf962865565cabb3d4b](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47728092015)
- [Previous exact-head Pages artifact validation #47728091992 — success at bc61574369fabf48b52d2bf962865565cabb3d4b](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47728091992)
- [Recipe manifest contract implementation checkpoint 45644fa18fd90a13700d00a86aaabe5a0dc20ffb](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/commit/45644fa18fd90a13700d00a86aaabe5a0dc20ffb)
- [Recipe catalog resolver implementation checkpoint a3d5074f0b9c584a2e9bf1a0875fc51816600138](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/commit/a3d5074f0b9c584a2e9bf1a0875fc51816600138)
- [Recipe catalog resolver source](../src/SingularityWorkshop.GameSystems/Recipes/RecipeCatalogResolver.cs)
- [Exact-head GameSystems CI run #48451223600 — success at `9c084d948bbfa10968daab8818f0e54ff5e3f436`](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/48451223600)
- [Exact-head Pages artifact validation #48451223522 — success; `gamesystems-pages` artifact, 8,457 bytes, SHA-256 `f9aeebd734cfb0037c8753fdf117864b6b14aea771f30254962c3f1a6ab9e907`](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/48451223522)
- [Validated source revision `9c084d948bbfa10968daab8818f0e54ff5e3f436`](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/commit/9c084d948bbfa10968daab8818f0e54ff5e3f436)
- [StoryBuilder destination-register refresh #6975ac2](https://github.com/TrentBest/StoryBuilder/commit/6975ac2c5798967ffcf6bfb64ff9043f2d835054)
- [First-person Mechanics Keep source `649659cfe5514242854c8a639622ced69ac7692a`](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/commit/649659cfe5514242854c8a639622ced69ac7692a) — exact-head [CI run #49024994930](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/49024994930) and [Pages artifact validation #49024994944](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/49024994944) both passed; artifact digest `sha256:8b5698aae25c9661a9bc15b77a022cdfb3cc991ffa1c03dc24f88beaac505682`. Artifact validation does not mean the public route is deployed.
- [Current GameSystems CI workflow](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/workflows/ci.yml)
- [Pages artifact validation workflow](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/workflows/pages.yml)

The former push-to-deploy workflow had one already-queued run, #13, which completed successfully and deployed older source SHA `a3ba1d483a7c3212846dbdd21c7f0679407114ff`. It was not the current development head and was not a CiAi/human-approved publication. The current Pages workflow has no deployment job or Pages write permission; it validates and uploads an exact site artifact only. A separate CiAi/human-approved publication step is required before the newer Field Station is published. No StoryBuilder runtime integration or unimplemented GameSystems roadmap item is implied by these build artifacts.
