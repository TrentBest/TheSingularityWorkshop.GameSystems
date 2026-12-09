# Unit composition foundation

**Status:** immutable generic composition snapshot implemented; Experience rules and derived-stat systems remain planned

`UnitCompositionState` provides a reusable composition-facing snapshot with:

- required stable unit identity and role;
- normalized trait, skill, and training identifiers;
- condition and morale as decimal values in the inclusive range `[0, 1]`;
- optional formation membership;
- an associated `LoadoutState` snapshot.

Trait, skill, and training identifiers are trimmed, de-duplicated with ordinal comparison, and ordinally sorted. The collections are defensive read-only snapshots. Invalid identity, role, blank identifiers, or out-of-range condition/morale are rejected at construction.

## Authority boundary

This type is a data contract, not a Warlords rules engine. It does not recruit units, determine formation legality, interpret trait or skill effects, calculate combat modifiers, persist a campaign, or decide whether a live Experience should adopt a changed loadout. The consuming Experience maps its authoritative unit data into this snapshot and retains authority over world-specific rules, balance, combat, and adoption.

Condition and morale are normalized storage values only. Their semantic interpretation and effects must be defined by the consuming Experience. Derived statistics and provenance traces are not implemented by this slice.

## Multi-realm Experience use

The composition contract is intentionally realm-neutral. A consuming Experience may compose units from multiple connected realms using the same snapshot shape, with stable identities and roles supplied by that Experience. For the planned Workshop-improved Warlords campaign, surface and underground units should both map through `UnitCompositionState` and its associated loadout; Warlords retains realm membership, exclusive-unit availability, cross-realm movement, and campaign adoption. No generic realm field or Warlords-specific rules are added here.

## Recipe and proof

The machine-readable contract is [`unit-composition.recipe.json`](../recipes/unit-composition.recipe.json). Deterministic contract tests live in `tests/SingularityWorkshop.GameSystems.Tests/Composition/UnitCompositionStateTests.cs`.

The next proving step is an Experience-owned adapter and fixture. It must demonstrate a real unit mapping without copying campaign/combat authority into GameSystems.
