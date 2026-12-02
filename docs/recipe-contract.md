# GameSystem Recipe Contract

**Status:** Initial design contract  
**Scope:** Reusable mechanics authored in GameSystems and adopted by Experiences.

A recipe is a versioned, inspectable contract for a coherent game mechanic. It is not merely a code package or a collection of tuning values. An Experience should be able to discover a recipe, understand its effects and constraints, propose an adoption, validate the proposal, and retain final authority over whether it is applied.

## Contract requirements

Every production-ready recipe must describe the following. Early prototypes may mark fields as provisional, but must not silently omit unknown requirements.

| Area | Required information |
|---|---|
| Identity | Stable recipe ID, display name, semantic version, maturity, purpose, tags |
| Capabilities | Capabilities provided and capabilities required |
| Ownership | Authoritative state owned by the recipe; state explicitly not owned |
| Data | Versioned data schema, defaults, units, valid ranges |
| Interaction | Commands, queries, events, lifecycle and state transitions |
| Composition | Extension points, attachment points, compatibility constraints |
| Policy | Configurable policy and balance surfaces, with safe defaults |
| Validation | Preconditions, invariants, rejection codes, explainable diagnostics |
| Determinism | Deterministic fixtures, ordering rules, random-seed policy where applicable |
| Adoption | Dependencies, expected host changes, conflicts, migration and verification guidance |
| Presentation | Optional semantic hints for consumers such as Renderer and Visualization |

## Manifest shape

The following JSON is an illustrative shape, not yet a committed machine schema. Keep identifiers stable and machine-readable; do not encode executable behavior in manifest text.

```json
{
  "schema": "singularity.gamesystem-recipe.v1",
  "id": "singularity.inventory",
  "version": "0.1.0",
  "name": "Inventory",
  "maturity": "experimental",
  "purpose": "Owns item custody and inventory capacity rules.",
  "tags": ["items", "inventory"],
  "provides": ["inventory.storage", "inventory.transfer"],
  "requires": [],
  "owns": ["inventory.instances", "inventory.capacity"],
  "commands": [],
  "queries": [],
  "events": [],
  "composition": [],
  "policies": [],
  "invariants": [],
  "fixtures": [],
  "adoption": {
    "hostApprovalRequired": true,
    "verification": []
  },
  "presentation": []
}
```

## Validation semantics

Validation should return structured results rather than a bare boolean. A result should identify:

- whether the proposal is valid;
- stable diagnostic code(s);
- affected entity / item / attachment point;
- the violated rule and relevant observed values;
- actionable correction guidance where possible.

A rejected proposal must not partially mutate authoritative state. Preview and comparison operations must be side-effect free. Applying a valid proposal is a separate, explicit host-authorized operation.

## Agent adoption lifecycle

1. Discover candidate recipes.
2. Inspect manifests, schemas, maturity, and ownership boundaries.
3. Compare requirements with the host Experience.
4. Propose a bounded change set and explain trade-offs.
5. Validate permissions, dependencies, compatibility, and conflicts.
6. Run deterministic tests or simulations.
7. Request host approval.
8. Apply only the approved change set.
9. Observe and report the resulting state.

AI may help discover, reason, and propose. It is not a runtime dependency and does not bypass host authorization.

## Deterministic game-action boundary

For game-playing mechanics, an agent proposes an action; the rules engine determines whether it is legal and applies it. The engine owns authoritative transition semantics, not the agent's strategy.

A board-game recipe should eventually expose enough contract to answer:

- What is the current state and whose turn is it?
- Which actions are legal in this state?
- What state results from applying a legal action?
- Is the game terminal, and what is the outcome?
- Can the match be replayed from its initial state and action history?

Checkers is a candidate deterministic fixture for this future family. It is not part of the current Warlords delivery gate.

## Warlords first-slice application

The first implementation must demonstrate the contract through Inventory, Equipment, and Unit Composition. In particular, equipment compatibility and derived-stat provenance must be inspectable and testable. Styling must not affect functional statistics.
