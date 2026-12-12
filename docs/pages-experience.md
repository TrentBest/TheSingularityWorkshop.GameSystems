# GameSystems Pages — Playfield Gate

**Purpose:** publish a diegetic, evidence-led front door for the reusable mechanics library. This is a documentation and operational experience, not a browser game and not an alternate implementation of the runtime.

## StoryBuilder alignment

StoryBuilder's own deployment decision keeps its first authoring host local-first through AnyApp; a hosted WebApp is explicitly not a prerequisite. Its diegetic-tool contract separates the real build record from fictional canon and requires visual displays to project actual structured data.

GameSystems follows those boundaries:

- The **Playfield Gate** is the consent-led arrival and teaching environment for the mechanics library.
- The **Playfield encounters** are presented as a lightweight CSS 3D Mechanics Keep with an opt-in introductory sequence and an accessible first-person rig (WASD / arrows, mouse look, E to inspect, plus touch movement). Four inspectable stations teach item custody/condition, generic unit composition, loadout proposals, and Experience adoption through bounded teaching models.
- The **proof ledger** links verified implementation, focused tests, CI, artifact validation, and shared Workshop passage coordination.
- The site is a projection of repository-owned facts. Its 3D scene is an educational navigation layer, not a game engine or live C# runtime. Warlords is the priority proving customer: Experiences owns the campaign rules and local playable board; GameSystems supplies reusable item, loadout, and unit-composition contracts.
- The loadout experiment and unit dossier use explicitly labeled teaching-fixture data. The loadout preview panel illustrates before/after inventory mass and volume, equipped identity changes, and accepted/rejected outcomes; it is not a live call to `LoadoutPreview`. Neither browser interaction executes the C# runtime or represents a live Warlords unit.

This is a repository-specific part of the wider Workshop story, not a disconnected product site. StoryBuilder's desktop-first authoring experience remains a separate concern.

The shared visitor map and coordination protocol are owned by [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21) and its [Ecosystem Narrative Charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md). GameSystems contributes the **Playfield Gate** destination: reusable deterministic mechanics, inspectable recipe contracts, and evidence for Experience-owned adoption. The Playfield Gate links back to the StoryBuilder Archive for shared orientation; this is navigation, not a direct dependency or runtime integration.

The domain boundary and proposed future Experience handshake are recorded in [StoryBuilder coordination — GameSystems Playfield Gate](storybuilder-coordination.md).

## First publication scope

The current site is a single-screen, responsive threshold into the Playfield rather than a set of menu-driven pages:

- **Arrival threshold:** an atmospheric hillside and original green portal; visitors explicitly choose when to enter. No automatic start, forced camera movement, or required audio. A reduced-motion-only direct-entry control bypasses the cinematic transition.
- **Playfield:** a first-person, CSS 3D Mechanics Keep with a four-station route. Visitors can walk the room, inspect each station, and compare the generic mechanics boundary with Warlords' Experience-owned authority. It is an original educational scene, not a full Renderer build or runnable Warlords game.
- **Loadout experiment:** a deliberately labeled teaching model for accepted and rejected identity-aware equip proposals. Its before/after diff illustrates inventory mass/volume and equipped-instance identity changes. It links to the actual `LoadoutPreview` implementation and four focused tests but does not execute the C# runtime or mutate authoritative state.
- **Unit Composition dossier:** a clearly illustrative sample record exposes identity, role, traits, skills, condition, morale, training, and formation. Its expandable explanation links these fields to the generic `UnitCompositionState` contract; sample values are not campaign data.
- **Proof ledger:** direct links to the exact LoadoutState and UnitCompositionState implementations, their focused tests, CI, artifact validation, and StoryBuilder's shared visitor-passage coordination issue.

Keep the experience responsive, keyboard-operable, and compatible with reduced-motion preferences. The portal descent and introductory cinematic are opt-in; visitors using reduced motion can enter directly. The FPS rig supports WASD / arrow movement, pointer-lock mouse look, E-to-inspect, direct station clicks, and touch movement controls. Focus is moved into the destination, the inactive arrival controls are made inert, and returning restores focus and interaction. All implementation claims must be backed by repository source, tests, documentation, or a linked workflow run.

## CiAi publication contract

The workflow is a build-and-artifact adapter for the CiAi Pages publication contract:

- `CiPagesPublicationPlanDraft`: repository `TrentBest/TheSingularityWorkshop.GameSystems`, source path `site`, source branch `development`, artifact `gamesystems-pages`.
- The declared build command runs the .NET 10 test project and writes `site/evidence.json` with the exact repository, ref, commit SHA, run ID, and workflow URL.
- The workflow validates `site/index.html` and uploads that exact directory as one Pages artifact for a later, explicitly approved publication step.
- All external Actions are pinned to full commit SHAs.
- Artifact validation is serialized with `cancel-in-progress: false`.
- Pushes to `development` build and upload an artifact only; they do not publish. This workflow has no Pages deployment job or Pages write permission. A later CiAi/human-approved publication step must consume the exact validated artifact. The current public deployment is not yet aligned with the latest development source. The workflow remains on `development`; `master` is not modified to expose manual dispatch.
- `master` remains release-aligned and is not used as the Pages source.

The source contract is implemented in CiAi's `CiPagesPublicationPlan` and `CiPagesWorkflowGenerator`, with contract tests covering deterministic plans, action pinning, least-privilege permissions, artifact identity, and manual source-branch enforcement. The workflow in this repository follows that generated contract.

## Important boundary and current limitation

CiAi's Pages plan and generator produce deterministic, inspectable workflow text. They do not themselves install workflows or prove that a deployment succeeded. This GitHub Actions workflow validates and packages the exact site revision but deliberately does not publish it. Publication remains a separate authority boundary: CiAi and an explicit human approval must authorize deployment of the verified artifact. A legacy push-triggered run #13 completed after the workflow safeguard was committed and deployed older source SHA `a3ba1d483a7c3212846dbdd21c7f0679407114ff`. That run was already queued before the safeguard; it is not the current development head and was not a CiAi/human-approved publication. No rollback or subsequent deployment has been performed. The deployed page exposes the exact publishing run and commit; this is deployment provenance, not a replacement for CiAi's wider exact-attempt evidence and last-known-good publication roadmap.

GitHub Pages must have its build source set to **GitHub Actions**. If the first deployment is rejected because Pages is configured for branch publishing, change that setting in the repository's **Settings → Pages → Build and deployment → Source**. The workflow cannot change repository Pages settings.

## Acceptance checks

- [ ] Public Pages URL serves the Field Station.
- [x] The Playfield provides an opt-in introduction and first-person 3D exploration of four mechanics stations; all interactions are educational projections, not live .NET runtime execution.
- [x] Warlords is identified as the priority Experience proving customer, with an explicit link to its local board draft and no false claim of a public play URL.
- [x] Latest first-person Mechanics Keep source `649659cfe5514242854c8a639622ced69ac7692a`: exact-head [GameSystems CI run #49024994930 — success](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/49024994930); [Pages artifact validation #49024994944 — success](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/49024994944). Artifact `gamesystems-pages`, 12,859 bytes, SHA-256 `8b5698aae25c9661a9bc15b77a022cdfb3cc991ffa1c03dc24f88beaac505682`; validation is not deployment.
- [ ] A push to `development` runs the test gate and creates an exact-SHA site artifact without publishing.
- [ ] Published evidence identifies the exact source SHA and workflow run.
- [x] Unit Composition contract and dossier added at source checkpoint `51fccb59c09d449d710da0a0fde355a4423e2117`; exact-head [CI run #48008122624 — success](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/48008122624).
- [x] Exact-head Pages artifact validation [run #48008122668 — success](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/48008122668); artifact `gamesystems-pages`, 7,785 bytes, SHA-256 `8692c292c6238315ba23a13004a93f0ecedf2a7ba0a382ae82f1e1fce20357d7`, retained for the approved publication path.
- [x] Pages validation checks the inline proof-ledger JavaScript syntax and verifies the embedded artifact manifest's repository, branch, commit SHA, run ID, and run URL.
- [x] Playfield exposes direct links to LoadoutState and its seven atomic transition tests, LoadoutPreview and its four focused tests, UnitCompositionState and its eight test cases, CI, artifact validation, and StoryBuilder's shared visitor-passage coordination issue.
- [x] Loadout preview teaching panel displays before/after mass, volume, equipped identity, and accepted/rejected proposal states while clearly remaining a browser fixture.
- [x] Reduced-motion visitors have a visible direct-entry action; the destination receives focus and the inactive arrival controls are inert until return.
- [x] Current Playfield Gate source at `51fccb59c09d449d710da0a0fde355a4423e2117`: exact-head CI and artifact validation passed; the Pages workflow runs the .NET test gate before packaging. The artifact is validated and retained for the approved publication path; no deployment was triggered.
- [ ] A failed test/build does not deploy.
- [ ] A separate CiAi/human-approved publication step deploys only the exact validated artifact.
- [ ] Replace the legacy run #13 deployment only through the approved publication path; do not deploy on push.
- [ ] Pushes and pull requests never publish autonomously.
- [ ] No merge, release, package publish, or branch deletion is performed by this deployment.
- [ ] Recipe status and links agree with the code, tests, and roadmap.
