# StoryBuilder coordination — GameSystems Field Station

**Status:** Coordinated domain boundary; no runtime integration claimed  
**Owner:** The Singularity Workshop GameSystems  
**Working branch:** `development`

## Role in the Workshop

GameSystems is the Workshop's **mechanics foundry**: a reusable library of deterministic game mechanics with inspectable contracts, validation outcomes, and evidence. Its public Field Station is the visitor-facing instrument for inspecting those mechanics and their implementation status.

The Field Station is a domain destination in the Workshop story. It is not a StoryBuilder authoring surface, a game-playing Experience, an AnyApp host, or a second source of narrative canon.

## Ownership boundaries

| Concern | Authority | GameSystems relationship |
|---|---|---|
| World canon, characters, places, historical claims, events, chronology, scenes, observer knowledge, continuity, manuscripts and publication editions | StoryBuilder | May be referenced by stable identity when a future Experience integration needs narrative context; GameSystems does not own or duplicate these records. |
| Reusable item definitions, inventory capacity and quantities, transfer proposals, equipment slots and assignments, compatibility outcomes, future composition rules | GameSystems | Owns these mechanics contracts and their deterministic implementation. |
| Live campaign/session state, Warlords balance and world-specific policies, deciding whether a proposed state change becomes authoritative | The consuming Experience | Configures and adopts GameSystems results through an explicit host-owned boundary. |
| Runtime composition and presentation | FSM_COS and the host/presentation owners | GameSystems supplies domain capability; it does not take over composition, rendering, or host lifecycle. |
| Build/test and publication evidence | Owning repository workflows and CiAi contracts | GameSystems links exact repository-owned evidence; a StoryBuilder narrative entry is not proof of implementation. |

A navigation link between repositories is discoverability, not a package dependency, runtime integration, or shared data contract.

## Current domain facts

The current implementation establishes two foundations:

- **Inventory:** item definitions, immutable inventory snapshots, mass/volume capacity accounting, and atomic paired-snapshot quantity transfers. Rejected transfers preserve both original snapshots.
- **Equipment:** immutable equipment snapshots, declared attachment slots, tag-intersection compatibility, and explicit equip/unequip outcomes. Rejected changes preserve the original snapshot.

The current model does not yet represent individual item instances, durability, unit composition, Warlords-specific handedness/size/training/ammunition constraints, derived-stat provenance, or a StoryBuilder adapter. These remain roadmap work and must not be presented as implemented.

## Future Experience handshake

The intended boundary is deliberately one-way in authority:

1. An Experience owns the campaign/session and supplies the relevant world-specific configuration and current authoritative state.
2. It asks GameSystems to validate or preview a bounded mechanics proposal.
3. GameSystems returns immutable proposed snapshots and structured diagnostics; it does not commit the Experience's live state.
4. The Experience decides whether and when to adopt the accepted result.
5. If that adoption produces a narrative event worth recording, a StoryBuilder-facing adapter may translate the accepted outcome into a **proposed** StoryBuilder event with source/provenance references.
6. StoryBuilder applies its own review, canon, chronology, observer-knowledge, and continuity rules. A mechanics result does not automatically become accepted canon, and a StoryBuilder event does not replace authoritative game state.

This is a design boundary, not an implemented integration. No direct GameSystems-to-StoryBuilder project dependency is proposed. Any future adapter belongs at an explicit Experience/integration boundary and must be backed by a concrete use case, stable identifiers, deterministic fixtures, and tests.

## Field Station narrative and navigation

The Field Station's three in-place views have distinct jobs:

- **Station:** identify the mechanics foundry, its ownership boundary, and the current Warlords proving ground.
- **Recipes:** expose the current Inventory and Equipment foundations and mark Item Instances and Unit Composition honestly as unfinished.
- **Evidence:** link the exact CI and Pages runs and distinguish implementation verification from publication provenance.

The StoryBuilder Archive is the shared narrative orientation and continuity destination. The Field Station links to it as a neighboring Workshop institution and to StoryBuilder issue #21 as the coordination record. The canonical visitor map remains StoryBuilder-owned; GameSystems contributes its owner-validated destination description rather than maintaining a competing ecosystem map.

## Evidence and source references

- [StoryBuilder ecosystem narrative charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md)
- [StoryBuilder coordination issue #21](https://github.com/TrentBest/StoryBuilder/issues/21)
- [StoryBuilder domain contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/STORY_DOMAIN_CONTRACT.md)
- [GameSystems recipe contract](recipe-contract.md)
- [GameSystems roadmap](roadmap.md)
- [Inventory foundation](inventory-foundation.md)
- [Equipment foundation](equipment-foundation.md)
- [GameSystems CI run #17](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47070455927)
- [GameSystems Pages deployment run #2](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47070455917)

The Pages deployment proves the static Field Station artifact was published from its identified source revision. It does not prove a StoryBuilder integration or any unimplemented GameSystems roadmap item.
