# Rail Operations — executable foundation

**Status:** experimental deterministic domain slice; not a train simulator.  
**Consumer:** [Model Railway Table Experience](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/89).  
**Recipe contract:** [rail-operations.recipe.json](../recipes/rail-operations.recipe.json).

## Implemented

The first executable contracts live under `src/SingularityWorkshop.GameSystems/Railway`:

- `TrackSegment` carries stable segment, endpoint, and block identities.
- `TrackTopology` is an immutable revision. It rejects duplicate segment IDs and validates an ordered route as a continuous path, including traversal in either direction.
- `RailwayBlockReservationState` returns immutable proposals for exclusive block reservations and release. A conflicting or unknown block fails without changing the original snapshot.
- `TrainConsist` validates an immutable ordered vehicle composition, unique vehicle identities, at least one locomotive, and adjacent front/rear coupler-interface compatibility.
- `RailwayTurnoutDefinition` binds a common leg and two selectable legs to a topology node. `RailwayTurnoutState` is an immutable position snapshot bound to the exact topology revision; position changes are proposals that return replacement snapshots.
- `RailwayRouteInterlocking` first validates graph continuity, then rejects routes that traverse a turnout through a branch other than its declared Normal/Diverging position. It also rejects a turnout snapshot from another topology revision.
- `RailwaySignalAspectDeriver` produces per-block Stop/Proceed proposals for an interlocked route. Proceed requires a reservation owned by the requesting train on the exact topology revision and no conflicting occupancy evidence; missing/foreign reservations and another train's occupancy produce Stop with stable diagnostics. Unknown or duplicate occupancy evidence is rejected.
- `RailwayDispatchClearance.TryIssue` creates immutable, revision-bound dispatch authorization only when the named reservation belongs to the requesting train, covers every route block, the turnout-interlocked route is valid, and every derived block aspect is Proceed. The clearance records the exact route, block set, train, topology revision, and reservation identity.
- `FreightCargoLot` defines a stable cargo identity, commodity, quantity, origin, and destination.
- `FreightCustodyState` requires exactly one initial custodian per cargo lot and records explicit, uniquely evidenced transfers between a facility, freight car, and delivered destination. It rejects stale custody expectations, duplicate evidence IDs, incorrect destinations, and changes after delivery.

The tests under `tests/SingularityWorkshop.GameSystems.Tests/Railway` cover continuous/disconnected routes, reverse traversal, unknown segments, duplicate identities, exclusive block reservations, immutable rejection, release, train-consist/coupler validation, loading, delivery, and cargo-custody evidence.

## Explicit limits

This slice does **not** yet implement:

- switch-throw FSM contracts or physical point-blade/motor feedback;
- dispatch scheduling/queues, signal hardware, braking curves, approach locking, overlaps, flank protection, clearance expiry/revocation, or timeout behavior;
- physical coupler actuation, uncoupling, and train handling;
- train kinematics, traction, braking, wheel/rail contact, derailment, or other physical dynamics;
- loading machinery, facility capacity, or actual cargo animation;
- Economy balances, reward issuance, offers, purchases, or settlement;
- FSM_API state-machine contracts or FSM_Execution orchestration;
- a playable Experience manifestation or Pages deployment.

The topology validates graph continuity from declared segment endpoints. The turnout interlocking validates route consistency against a declared Normal/Diverging position; it does not prove geometric alignment, grade suitability, gauge compatibility, physical point-blade position, or physical traversability. Signal derivation is intentionally conservative and limited to reservation ownership plus supplied block-occupancy evidence; it is not a complete signaling or dispatch system. Those remain Experience and Physics integration work. The cargo state records custody evidence; it does not itself perform loading or unloading.

## Ownership boundaries

- GameSystems owns these reusable immutable mechanics contracts and deterministic invariants.
- Experiences owns the table, track layout authoring, turnout operating policy, train/cab commands, jobs, cargo handling workflow, and progression.
- Physics owns terrain/elevation/grade and supported vehicle-track physical evidence.
- FSM_API owns domain FSM semantics and contracts; FSM_Execution orchestrates their execution.
- Economy owns virtual currency, balances, rewards, offers, settlement, receipts, and project finance.

A successful reservation is not proof of physical clearance. A declared turnout position is not proof that the switch mechanism reached that position. A cargo transfer is not proof that a crane or loading machine physically operated. A completed freight job is not an Economy settlement. Keep those proofs distinct.
