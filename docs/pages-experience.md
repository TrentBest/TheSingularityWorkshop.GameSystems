# GameSystems Pages — Field Station

**Purpose:** publish a diegetic, evidence-led front door for the reusable mechanics library. This is a documentation and operational experience, not a browser game and not an alternate implementation of the runtime.

## StoryBuilder alignment

StoryBuilder's own deployment decision keeps its first authoring host local-first through AnyApp; a hosted WebApp is explicitly not a prerequisite. Its diegetic-tool contract separates the real build record from fictional canon and requires visual displays to project actual structured data.

GameSystems follows those boundaries:

- The **Field Station** is the public entry point into the mechanics library.
- The **Recipe Bench** explains fungible inventory quantities, individual item custody, identity-aware Equipment assignments, and atomic loadout transitions.
- The **Evidence Console** distinguishes verified implementation, artifact validation, deployment provenance, and planned work.
- The site is a projection of repository-owned facts. It does not own mechanics, balance, Warlords rules, or Experience state.
- No mock combat, fake inventory interaction, or unimplemented unit-composition preview is presented as working functionality.

This is a repository-specific part of the wider Workshop story, not a disconnected product site. StoryBuilder's desktop-first authoring experience remains a separate concern.

The shared visitor map and coordination protocol are owned by [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21) and its [Ecosystem Narrative Charter](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_NARRATIVE_CHARTER.md). GameSystems contributes the **Mechanics Foundry / Field Station** destination: reusable deterministic mechanics, inspectable recipe contracts, and evidence for Experience-owned adoption. The Field Station links back to the StoryBuilder Archive for shared orientation; this is navigation, not a direct dependency or runtime integration.

The domain boundary and proposed future Experience handshake are recorded in [StoryBuilder coordination — GameSystems Field Station](storybuilder-coordination.md).

## First publication scope

The current site is a single-screen, responsive threshold into the Playfield rather than a set of menu-driven pages:

- **Arrival threshold:** an atmospheric hillside and original green portal; visitors explicitly choose when to enter. No automatic start, forced camera movement, or required audio.
- **Playfield:** an original spatial illustration that introduces reusable mechanics as discoverable world contracts. It is presentation, not a claim of a full 3D Renderer build or a runnable game.
- **Loadout experiment:** a deliberately labelled teaching model for accepted and rejected identity-aware equip proposals. It does not execute the C# runtime or mutate authoritative state.
- **Proof ledger:** direct links to the exact LoadoutState implementation, its focused tests, the CI run, artifact validation, and StoryBuilder's shared visitor-passage coordination issue.

Keep the experience responsive, keyboard-operable, and compatible with reduced-motion preferences. All implementation claims must be backed by repository source, tests, documentation, or a linked workflow run.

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
- [ ] A push to `development` runs the test gate and creates an exact-SHA site artifact without publishing.
- [ ] Published evidence identifies the exact source SHA and workflow run.
- [x] Current development revision `131db42079943d23e66b0e4174358e73b8e3b334`: [CI run #48 — 42/42 tests passed](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47263924094).
- [x] Exact site artifact validation: [run #33 — success](https://github.com/TrentBest/TheSingularityWorkshop.GameSystems/actions/runs/47263924166); artifact `gamesystems-pages`, SHA-256 `646f173c82591ae8ff9413094531cfaba2ce30f6787265d62709fb2b48469303`.
- [x] Playfield experiment now exposes direct links to the loadout implementation, its seven focused contract tests, both exact workflow runs, and StoryBuilder's shared visitor-passage coordination issue.
- [ ] A failed test/build does not deploy.
- [ ] A separate CiAi/human-approved publication step deploys only the exact validated artifact.
- [ ] Replace the legacy run #13 deployment only through the approved publication path; do not deploy on push.
- [ ] Pushes and pull requests never publish autonomously.
- [ ] No merge, release, package publish, or branch deletion is performed by this deployment.
- [ ] Recipe status and links agree with the code, tests, and roadmap.
