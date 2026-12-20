# GameSystem Recipe Contract

**Status:** Machine-readable manifest contract 1.0.0 implemented; behavior coverage remains recipe-specific  
**Scope:** Reusable mechanics authored in GameSystems and adopted by Experiences.

A recipe is a versioned, inspectable contract for a coherent game mechanic. It is not merely a code package or a collection of tuning values. An Experience should be able to discover a recipe, understand its effects and constraints, propose an adoption, validate the proposal, and retain final authority over whether it is applied.

## Contract artifacts

The stable manifest envelope is identified by `singularity.gamesystem-recipe/1.0.0`:

- JSON Schema: [`contracts/recipe-manifest.schema.json`](../contracts/recipe-manifest.schema.json)
- Runtime structural validator: [`RecipeManifestValidator`](../src/SingularityWorkshop.GameSystems/Recipes/RecipeManifestValidator.cs)
- Inventory recipe: [`recipes/inventory.recipe.json`](../recipes/inventory.recipe.json)
- Equipment recipe: [`recipes/equipment.recipe.json`](../recipes/equipment.recipe.json)
- Loadout recipe: [`recipes/loadout.recipe.json`](../recipes/loadout.recipe.json)
- Rail Operations recipe: [`recipes/rail-operations.recipe.json`](../recipes/rail-operations.recipe.json)

The schema contract and recipe semantic version are separate fields. The checked-in recipes currently declare version `1.0.0` while retaining `experimental` maturity: the number identifies the manifest's declared recipe revision, not a claim that every planned capability is complete or production-stable. Do not create parallel schema shapes for unfinished capabilities; extend the common contract deliberately and preserve compatibility.

## Manifest requirements

| Area | Required information |
|---|---|
| Identity | Stable recipe ID, display name, semantic version, maturity, purpose, tags |
| Capabilities | Capabilities provided and capabilities required |
| Ownership | Authoritative state owned by the recipe; state explicitly not owned |
| Interaction | Commands, queries, events, lifecycle and state transitions |
| Composition | Extension points, attachment points, compatibility constraints |
| Policy | Configurable policy and balance surfaces, with safe defaults |
| Validation | Preconditions, invariants, rejection codes, explainable diagnostics |
| Determinism | Deterministic fixtures and ordering rules where applicable |
| Adoption | Dependencies, expected host changes, migration and verification guidance |
| Presentation | Optional semantic hints for consumers such as Renderer and Visualization |

Each manifest is JSON data. It does not encode executable behavior. Commands and queries describe the supported surface; executable behavior remains in the library and must be backed by tests.

## Validation semantics and current implementation

`RecipeManifestValidator.Validate` returns an immutable result with stable diagnostic codes. It checks:

- JSON syntax and object root;
- the exact supported schema identifier;
- recipe identity, three-part numeric version, name, purpose, and maturity;
- required string arrays, non-empty entries, and duplicate values;
- command/query/event/composition/policy/invariant/fixture/presentation entry shape and unique IDs;
- adoption approval and verification fields;
- unknown root, entry, and adoption properties.

The test project loads every checked-in recipe and validates it. It also tests malformed input, wrong schema identifiers, unknown properties, and duplicate capabilities.

`RecipeCatalogResolver.Resolve` performs the next semantic layer across a supplied set of structurally valid manifests. It rejects duplicate recipe identities, reports required capabilities with no provider, reports capabilities with multiple providers as ambiguous, and returns a deterministic capability-to-provider map only for uniquely resolved capabilities. Invalid manifests contribute their structural diagnostics and are excluded from resolution. The checked-in Inventory, Equipment, and Loadout catalog is tested as one resolvable set. Rail Operations is currently an experimental recipe with an initial executable topology/reservation slice. Physics evidence remains an explicit composition boundary rather than a declared catalog requirement until a provider registers the exact capability contract. No physical train dynamics are claimed.

Catalog resolution is still not a full semantic proof that a declared command exists or that its runtime behavior matches the description. It also does not authorize a host Experience to adopt a recipe, validate host-specific compatibility, or execute migration. Those remain responsibilities of later behavior verification and host-policy/adoption layers. CI passing proves the current checked-in manifests satisfy structural validation and catalog capability resolution; it does not prove every described future capability exists.

## Rail Operations executable subset

The experimental Rail Operations recipe now has a small executable foundation: immutable track-topology revisions with ordered route-continuity validation, exclusive block-reservation snapshots, and freight-cargo custody transitions with unique evidence and destination checks. See the [Rail Operations foundation](railway-operations-foundation.md) for exact implementation boundaries and limitations. Turnout actuation, signal derivation, physical coupling/handling, physical train motion, loading machinery, FSM_API/FSM_Execution integration, and Economy settlement remain unimplemented. A basic ordered consist and coupler-interface compatibility validator now exists. Structural manifest validation and the current executable slice do not prove those future capabilities.

## Validation outcomes and state authority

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

The current executable foundation covers inventory stacks and instances, shared mass/volume capacity, transfers, equipment slots with tag-intersection compatibility, identity-aware assignments, and atomic local loadout transitions. The three manifests describe those existing surfaces and their current boundaries.

Unit Composition, richer compatibility, item materials/durability/functional properties, modifiers, derived-stat provenance, preview/compare workflows, and Experience adoption are still future work. Experiences owns Warlords-specific unit, kingdom, campaign, and combat rules. Styling must not affect functional statistics.
