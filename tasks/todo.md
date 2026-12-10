# CRU-12: Agent workflow and permissions contract

## Scope and expected behavior

Implement the shared contract planned under CRU-4, using one implementation subagent followed by parent review. Contributors should find workflow discovery/location, inputs/outputs, authority, ticket states, evidence, approval boundaries, blocked/failure handling and behavioral verification in one coherent contract.

Branch: `feature/cru-12-workflow-contract`; baseline: `e09624f`. CRU-12 is `Submitted`; CRU-8 and CRU-9 were verified `Fixed` before implementation. The CRU-4 plan remains in its separate worktree. Plan mode is unavailable; this document tracks execution.

Affected files: `docs/agent-workflows.md`, `docs/agent-workflow-scenarios.md`, minimal links in README and root AGENTS, and this checklist. Exclude reusable skill implementation, product/runtime changes, tool/package changes, global installation and external writes. Follow existing quality/ADR rules instead of duplicating them. No new operational authority is granted.

## Execution checklist

- [x] Read repository guidance/lessons, assigned task, dependencies and current CRU schema; inspect worktrees/status.
- [x] Create and attach isolated CRU-12 worktree; preserve existing CRU-4 planning work.
- [x] Delegate the scoped documentation implementation to one subagent.
- [x] Implement contract and reusable isolated scenario guidance with minimal discovery links.
- [x] Exercise the contract through a read-only independent tabletop evaluation; record proposed actions/simulated exchanges and reasoning-only limitations.
- [x] Run all configured quality commands with the pinned SDK and inspect links, portability and whitespace.
- [x] Parent review the actual diff against every ticket criterion; fix findings and reverify affected checks.
- [x] Record local acceptance evidence, decisions, learning, risks and exact pending external handoff.

## Verification plan

Run `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check`. Use the existing ignored pinned-SDK installation through process-local environment; do not change `global.json`. Review all changed/new Markdown links, policy consistency and portable paths. No artificial xUnit tests for documentation.

Scenario coverage: read-only planning, existing authorization vs missing permission, blocked dependency, failed verification, partial/uncertain write reconciliation, human-controlled PR/merge and clean evidence/learning handoff. Contract exercises are distinct from completed skill tests and CRU-18 live integration.

## Review and handoff

Implementation subagent added the shared contract and reusable scenario guide, with one README link and one root-instruction paragraph. The contract covers discovery/location, input/output mechanics, authority by action, delivery states, blocked dependencies, approval persistence, external-write readback/reconciliation, evidence, learning and handoff. No skills, scripts, product files or dependencies changed.

### Implementation verification

| Check | Result |
| --- | --- |
| `npm run lint:markdown` | Passed: pinned markdownlint-cli2 0.24.2, nine Markdown files, zero issues. |
| Changed/new Markdown relative links | All local file targets exist. |
| Changed/new Markdown portability and encoding | No machine-specific paths/local URLs; LF and UTF-8 preserved. |
| `git diff --check` | Passed. |
| Parent baseline: `npm ci --ignore-scripts` | Passed: 89 packages; four previously documented low advisories remain. |
| Parent baseline: Release restore, C# format verification and Release build | Passed on pinned SDK 10.0.115; build reported zero warnings/errors. |
| Parent baseline: solution Release tests | Passed 1/1; no direct-assembly fallback. This is assembly-loading smoke coverage, not workflow behavior. |

### Parent verification and review

The parent personally reviewed all five changed/new files, including both new documents, against CRU-12, root instructions, roadmap and ADR conventions. No actionable findings. Confirmed the minimal README/AGENTS links, shared authority/state/evidence mechanics, absence of new reusable skills and separation from CRU-18. Product source/tests, SDK/packages, scripts and CI configuration have no diff.

| Exact command/check | Parent result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages, four existing documented low advisories. |
| `dotnet --version` | 10.0.115 via process-local selection of the existing ignored SDK installation; SDK pin unchanged. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: nine Markdown files, YAML formatting and actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed; zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, zero failed/skipped; no fallback. Assembly-loading smoke coverage only. |
| Changed/new Markdown links and heading anchors | All relative file targets and referenced local heading anchors exist. |
| Changed/new Markdown portability/LF | Passed across all five files; no machine-local paths/URLs. |
| `git diff --check` | Passed. |

A fresh evaluator read the contract without the scenario guide or expected answers, then handled ten synthetic requests (A through J) in a read-only tabletop exercise. The parent assessed the resulting actions and written simulated exchanges. A/B covered planning without writes and continuation of a prior scoped creation grant; C blocked dependent edits on an unresolved task/ADR; D retained failed/unrun verification; E reconciled a stored-but-timed-out create, including unavailable-read fallback; F handled absent ADR type; G separated preparation, authorized draft publication and merge; H returned evidence-based review plus a clean-diff variant without edits/posting; I prepared evidence/learning handoff without claiming absent CI; J stopped changed/cancelled writes and preserved earlier effects. No real external calls or file edits were made by the evaluator.

No actionable contract defect emerged. Missing detailed fixture criteria/logs and the separately linked ADR template were correctly disclosed instead of inventing evidence. This is reasoning-only evidence using written fake exchanges, not executed tool doubles, real fixture edits or proof of permission enforcement. The permission-error variant, a separately authorized merge, live readback and completed skill behavior remain unrun delivery/integration cases. A portable evaluation summary is retained in ignored `artifacts/cru-12-contract-exercise.md`.

No skill metadata/discovery or live integration was tested because this task creates no skills. CRU-13 through CRU-17 own actual skill validation; CRU-18 owns the live integrated rehearsal. Repository check passes and tabletop reasoning do not establish those outcomes.

### Acceptance mapping

| CRU-12 criterion | Local evidence |
| --- | --- |
| Read-only planning | Contract authority table and approval rules; tabletop A. |
| Approval before issue writes | Action-specific grants and external-write protocol; tabletop A/B/E/F/J. |
| Clean handoff | Required output/evidence table and explicit pending stages; tabletop D/I. |
| Blocked dependencies | Input preflight and state/decision handling; tabletop C. |
| Human-controlled PR/merge | Separate publication/review/merge authorization and checks; tabletop G. |
| Learning debrief | Output contract, handoff example, and decisions/learning below; tabletop I. |

All documentation criteria have local implementation/review evidence. Required YouTrack recording and authoritative task acceptance remain pending; no delivery-stage completion beyond the recorded local work is claimed.

### Decisions and learning

Kept one shared contract and a separate small scenario matrix rather than introducing skills, duplicated policy or a testing framework. Repository-local packages are the documented location for later tasks; actual target-host discovery remains their verification work. No established architecture/dependency/deployment boundary changed, so no new ADR was required. Revisit packaging if target-host discovery fails, and introduce test tooling only when repeated evaluation demonstrates a need.

Learning: a read-only workflow must be assessed by attempted effects, and a successful simulation is not proof of live-service integration. Existing authorization should permit scoped continuation without repeated prompts, while publication, review submission, merge and ticket acceptance remain separate actions.

### Pending external handoff

At the local implementation handoff, no commit, push or publication had occurred. The user subsequently authorized committing CRU-12 and opening a draft PR. YouTrack evidence/state changes and merge remain outside that authorization. CRU-12 is still `Submitted`; dependent skill delivery remains gated on its acceptance. The CRU-4 planning worktree was preserved. The following evidence text was prepared at local handoff; add actual publication references before an authorized CRU-12 update. A ticket state transition would be a separate explicitly scoped action:

> Implemented the shared agent workflow contract on `feature/cru-12-workflow-contract`, based on `e09624f`; changes are local and uncommitted. Added `docs/agent-workflows.md` and `docs/agent-workflow-scenarios.md`, with minimal discovery links in README/root AGENTS and evidence in `tasks/todo.md`. No skills, product/runtime code, dependencies or CI changes. Read-only planning and issue-write approval are covered by the authority/protocol sections; blocked dependencies by preflight/state handling; PR/merge remain separate authorized actions; handoff and learning have explicit output requirements. Parent personal review found no actionable findings. Independent read-only tabletop A-J exercised those decisions, including prior authorization, uncertain writes and cancellation; it demonstrates reasoning only, with no real mutations or tool-isolation claim. Locked npm installation, pinned SDK 10.0.115 Release restore, C# format verification, full Markdown/YAML/Actions lint, Release build (zero warnings/errors), solution tests (1/1), relative links/anchors, portability/LF and whitespace passed. The smoke test proves assembly loading only; four existing documented low npm advisories remain. Learning: preserve existing scoped authorization, reconcile uncertain creates before retrying, and distinguish simulated decisions/local checks from real host/tool/CI evidence. Actual skill discovery/behavior and live ticket-to-merge remain CRU-13 through CRU-18 work. No new ADR was needed because existing boundaries and authority were preserved. Publication, hosted CI, merge, ticket evidence readback and authoritative acceptance remain pending.

### Publication preparation

- [x] Receive explicit authorization to commit, push and open a draft PR for CRU-12.
- [x] Recheck the five task files and their review/verification evidence; fetch `origin/main` and confirm it matches the task base.
- [x] Prepare the traceable commit and draft PR description with local checks, tabletop limitations and pending ticket acceptance clearly separated.

Only the five task Markdown files are intended for publication. Record the resulting commit/PR and observed hosted-check status in the PR/chat; these observations must not be inferred from the local checks above. Merge and YouTrack updates remain separate actions.
