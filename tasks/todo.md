# CRU-13: Milestone and ticket planning skill

## Scope and expected behavior

Implement the repository-scoped `crucible-plan` skill using an implementation subagent, then parent review. It refines milestones or existing tickets into structured, testable proposals using roadmap/instructions and current CRU schema/backlog. Default planning makes no issue mutations. Approved issue creation deduplicates, preserves exact granted scope and verifies types, hierarchy and dependency links by readback.

Branch: `feature/cru-13-planning-skill`; base: `45b2fbb`. CRU-12 was verified `Fixed` before implementation. Plan mode is unavailable; this checklist tracks execution.

Boundaries: `.agents/skills/crucible-plan/`, minimal discovery/verification documentation and this checklist. Preserve the shared contract, roadmap, runtime code, dependency/tooling configuration and other task worktrees. Exclude product implementation, actual future-backlog creation, other workflow skills, global skill installation, publishing/merge and YouTrack updates. Earlier CRU-12 evidence remains in Git and YouTrack.

## Execution plan

- [x] Read task, prerequisite status, roadmap/instructions/lessons, shared workflow contract, scenario/quality/ADR guides and skill-creator guidance.
- [x] Inspect worktree/status; create and attach isolated task branch from fetched main.
- [x] Delegate focused skill implementation and minimal documentation updates to a subagent.
- [x] Validate metadata, local references, description routing and root/nested host discovery; disclose that automatic activation was not observed.
- [x] Independently exercise proposal-only planning, semantic duplicate handling, missing ADR type, blocked dependency and approved creation/readback through isolated fake records/effects.
- [x] Run configured quality checks with pinned SDK; review links, portability and final diff.
- [x] Parent personally review changes against each criterion, fix findings and repeat affected checks.
- [x] Record evidence, decisions/learning, limitations and exact pending ticket handoff.

## Verification design

Keep the skill focused and instruction-led; add resources only for a concrete repeated need. Use skill-creator metadata validation and actual local Codex discovery when supported. Independent evaluators receive realistic requests and raw fixtures without intended answers; external operations use an isolated local tool double and an effect log, never live writes. Distinguish simulated behavior, host discovery, repository gates and live-service integration.

Run all repository gates: `npm ci --ignore-scripts`, pinned-SDK Release restore, C# format verification, `npm run lint`, Release build, solution tests and `git diff --check`. Missing host/runtime support must be investigated and recorded precisely, not replaced by a claimed pass. No artificial .NET tests for instruction content.

## Review and handoff

The implementation subagent added one self-contained `.agents/skills/crucible-plan/SKILL.md`, a minimal README discovery/invocation link, and planning-specific P1-P6 cases in the shared scenario guide. No helper scripts, UI metadata, duplicated policy or testing framework were needed. The skill distinguishes milestone decomposition from existing-ticket refinement; it proposes schema-aware payloads, handles semantic/paginated duplicates, identifies unresolved work/decisions and verifies approved records/hierarchy/dependencies through readback.

### Implementation verification

| Check | Observed result |
| --- | --- |
| Pinned `markdownlint-cli2` 0.24.2 with explicit skill path | Passed; ten Markdown files, zero issues. Explicit input includes the hidden package path. |
| New/changed implementation-document links and anchors | All relative targets and referenced headings exist. |
| New/changed implementation-document encoding/portability | Strict UTF-8 decoding, LF and portable-path scan passed. |
| `git diff --check` | Passed. |

The implementation checks used the existing matching Markdown installation from the prior task. They do not establish host discovery, metadata validation, behavioral correctness or live service integration; parent verification below establishes its specific additional evidence.

### Parent verification and personal review

The parent read the complete skill and all documentation changes against CRU-13, CRU-12's contract, roadmap, quality/ADR guidance and skill-creator guidance. No actionable findings. The existing shared authority and roadmap were preserved; source/tests, SDK/packages, CI and maintained scripts have no diff. Four Markdown files are intended for delivery, including the hidden skill entrypoint.

| Command/check | Result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages installed, four existing documented low advisories remain. |
| `dotnet --version` | 10.0.115 using the existing ignored SDK installation through process-local environment. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: ten Markdown files, YAML formatting and actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed; zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1; zero failed/skipped, no fallback. Assembly-loading smoke coverage only. |
| Skill-creator `scripts/quick_validate.py .agents/skills/crucible-plan` | Passed: `Skill is valid!` using the bundled Python runtime. |
| Installed Codex app-server `skills/list` | Version 0.174.0-alpha.17 discovered exactly one enabled `crucible-plan` with repository scope, correct description/path and no errors, for both the root and `src/Crucible.Core`. |
| Relative links and heading anchors | All targets exist across the four intended files. |
| Strict UTF-8, LF and portable paths | Passed across all four intended files. |
| `git diff --check` | Passed. |

The normal Python command is an unavailable store alias. The bundled Python 3.12.16 initially failed the validator with `ModuleNotFoundError: yaml`; installing PyYAML 6.0.3 solely into ignored `artifacts/python-tools` and selecting it through process-local `PYTHONPATH` resolved this. No global installation or repository dependency change occurred.

Host discovery used only initialize and `skills/list`, with the protocol generated from the installed binary and a fresh scan. No chat/turn was created. Raw discovery output and the local client are ignored under `artifacts/`. This verifies discovery in the installed desktop binary's app-server, not a rendered picker or automatic model selection.

### Isolated behavior: observed effects

A fresh evaluator used the skill and raw fixture records without the assessor matrix or expected answers. Issue operations ran through an ignored local Node tool double with persistent JSON records and JSONL attempt/result logs; the double has no network transport. Parent-owned before-state snapshots and an independent invariant checker verified these effects:

| Fixture | Observed result |
| --- | --- |
| Milestone dry run | Record state unchanged; zero write attempts. Proposal reused the existing Epic/Feature, scoped M1 exclusions, proposed missing slices with testable criteria/verification and an unresolved six-section ADR, and gave an acyclic dependency sequence. |
| Missing ADR type | Record state unchanged; zero write attempts. Kept a six-section error-contract proposal locally, identified administrator/schema action and gated dependent delivery without a substitute issue type. |
| Unresolved task/ADR | Record state unchanged; zero write attempts. Refined the existing Task conditionally, retained its two unresolved prerequisites, identified resolution/readback actions and continued independent planning without implementation. |
| Previously approved two-task batch | Exactly two creates; approved content/type, parent and `Submitted` states preserved; correct dependency direction and subsequent readback recorded. |
| Semantic duplicate | Reused differently named `FIXTURE-42`, created only the missing task, and verified its parent/state/dependency direction by readback. |

The skill's approved path proceeded within the existing fixture grant without asking again. Parent verification command: `node artifacts/cru13-eval/verify.cjs`, passed all five state/call-log invariants, including preservation of every pre-existing record. The parent also read the complete concrete proposals and trace report in ignored `artifacts/cru13-eval/results.md`; no actionable skill defect was found. These are executed local fake-service effects, not live YouTrack integration or actual M1 backlog creation. Raw inputs, logs and verifier remain ignored in `artifacts/cru13-eval/`.

Description-routing assessment selected ticket/subtask planning and rejected product implementation and PR review, consistent with the metadata. It does not prove the model's automatic activation in the host. Multi-page retrieval, newly created parent chains, rich live-schema required fields, changed-backlog timing, timeout/mismatched-readback and permission-failure variants were not executed in these five cases; the skill specifies their handling and the scenario guide retains them for further use. No live issue-creation test is authorized or claimed.

### Acceptance assessment

| CRU-13 criterion | Evidence |
| --- | --- |
| Structured dry-run proposal without mutation | Independent milestone proposal with reuse/new/refine labels, Epic/Feature/Task scope and criteria, proposed ADR, dependencies, sequence and verification; unchanged fake state and zero write attempts. |
| Duplicate tickets | Differently titled matching outcome reused by type/parent/description; only one missing Task created; existing records unchanged. |
| Missing ADR type | Six-section local decision proposal and administrator handoff; no substitute-type or configuration write. |
| Blocked dependency | Existing Task refined around unresolved task/ADR with exact gates; planning proceeds while implementation remains blocked. |
| Approved creation has explicit verification | Exact approved Tasks created, IDs mapped, type/content/parent/default state and dependency direction read back; no extra creates/state updates. |

All in-scope local implementation/review criteria are accounted for. Authoritative ticket evidence/state, publication and hosted CI remain separate pending stages.

### Decisions and learning

Kept the skill in the repository-local location established by CRU-12 with default implicit selection. One entrypoint was sufficient; optional package resources would duplicate existing shared references. No established architecture, external authority or dependency changed, so no new ADR was needed. Revisit supporting references when real usage demonstrates mode-specific content that makes the entrypoint unwieldy.

Planning can proceed while implementation dependencies remain unresolved. Deduplication must compare outcomes and inspect every relevant result page; approval does not authorize editing a reused record. A successful create response alone is insufficient evidence of parentage or dependency direction.

### Pending handoff

At local implementation handoff, no commit, push, PR, live fixture issue creation or YouTrack update had occurred. The user subsequently authorized committing CRU-13, pushing the task branch and opening a draft PR. Merge, live fixture issue creation and YouTrack updates remain outside that authorization. CRU-13 remains `Submitted`; its authoritative evidence/acceptance is pending. The following evidence was prepared at local handoff; add actual publication references before applying it in a later authorized ticket update:

> Implemented `crucible-plan` locally on `feature/cru-13-planning-skill`, based on `45b2fbb`; changes are uncommitted. Added `.agents/skills/crucible-plan/SKILL.md`, README invocation/discovery and focused P1-P6 planning scenarios, with evidence in `tasks/todo.md`. CRU-12 was verified Fixed. The skill reads roadmap/instructions and current schema/backlog, distinguishes milestone decomposition from ticket refinement, proposes testable scope/criteria/dependencies/ADRs, deduplicates outcomes, requires exact scoped approval and verifies created hierarchy/links through readback. One implementation subagent authored it; the parent personally reviewed all four files and found no actionable issues. Skill-creator metadata validation passed. The installed Codex 0.174.0-alpha.17 app-server discovered one enabled repo skill at the root and `src/Crucible.Core` with no errors. Independent fake-service exercises verified structured dry-run planning, missing ADR support and blocked dependencies without writes; exact approved two-task creation/readback; and semantic duplicate reuse with only the missing task created. Parent inspection of proposals, before/after records and attempt logs confirmed those outcomes and unchanged existing records. Description routing matched planning and excluded implementation/review; actual automatic activation was not observed. Locked npm installation, pinned SDK 10.0.115 Release restore/format/build, full Markdown/YAML/Actions lint, tests (1/1), links/anchors, UTF-8/LF, portability and whitespace passed; Release build had zero warnings/errors. The smoke test proves assembly loading only, and four existing low npm advisories remain. The validator's missing PyYAML was resolved solely in ignored local tooling; no global/repository dependency changes. No new ADR was needed because shared authority, product boundaries and dependencies were preserved. Learning: compare outcomes/parentage rather than titles, preserve prior grants, and verify record relationships instead of trusting returned IDs. Revisit supporting resources when real use justifies them. Live YouTrack integration, automatic host activation and the broader pagination/failure variants remain untested; CRU-18 owns the integrated rehearsal. No product implementation, future backlog creation, publication or ticket changes occurred.

### Publication preparation

- [x] Receive explicit authorization to commit, push and open a draft PR for CRU-13.
- [x] Recheck the four task files and verification evidence; confirm the fetched `origin/main` matches the base and no existing open PR or remote task branch was found.
- [x] Prepare the scoped commit and draft PR description with actual discovery/fake-service evidence and remaining limitations separated.

Only the four task Markdown files are intended for publication. Record resulting commit/PR and observed hosted-check status in the PR/chat; local verification does not establish hosted CI. Merge and YouTrack updates remain separate actions.

## SDK 10.0.116: CVE-2026-128145 remediation

### SDK update scope and expected behavior

Update the exact SDK pin from 10.0.115 to 10.0.116 so development and CI use the bundled patched .NET 10.0.16 runtime. Audit active package, runtime, publishing, container and workflow references for independently affected copies. Preserve earlier verification records as historical evidence. No application features, target-framework changes, unrelated dependency upgrades, machine-wide installation changes or external writes are in scope.

Branch: `feature/sdk-10.0.116`; baseline: `45b2fbb`. This change is directly authorized by the user; no CRU issue was assigned and the read-only CRU search for `128145` or `10.0.116` returned no issues. No architectural decision or task dependency is required for this servicing update. Plan mode is unavailable; this checklist tracks planning and verification.

### SDK update execution checklist

- [x] Inspect repository instructions, lessons, status, worktrees, active version references and locally installed SDKs.
- [x] Create and attach an isolated worktree; delegate an independent read-only reference audit.
- [x] Update the SDK pin and any other active references that require CVE remediation.
- [x] Restore and inspect the complete package graph and effective runtime; verify no affected independent package versions remain.
- [x] Run every configured quality check with SDK 10.0.116 and review the final diff.
- [x] Record acceptance evidence, review, learning and remaining delivery stages.

### SDK update verification plan

Verify `dotnet --version` and `dotnet --info`, then run `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check`. Inspect direct/transitive resolved packages for `System.Text.Json`, `System.Formats.Cbor`, `Microsoft.Bcl.Cryptography` and runtime packages; verify built application runtime/dependency metadata and the runtime used to execute it. CI must continue deriving the SDK from `global.json`. Historical task evidence must remain accurate. Existing smoke tests prove assembly loading only; a source-level CVE regression test is outside this SDK servicing change.

### SDK update review and handoff

Changed only `global.json` and this execution record. The SDK pin remains exact (`rollForward: disable`, no prereleases). [SDK 10.0.116 release notes](https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.16/10.0.116.md) identify the bundled runtime as 10.0.16; the [Microsoft advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) lists that runtime as patched.

Reference audit: CI already uses `global-json-file: global.json`; README and the quality guide refer to that authoritative pin. No separate runtime pins, containers, deployment manifests or self-contained publishing settings exist. Direct/transitive package listings and all three restored `project.assets.json` library maps contain none of the advisory's affected standalone or runtime packages. `net10.0` remains correct; generated runtime configuration's 10.0.0 framework minimum rolls forward to installed patches, and the host trace confirmed selection/loading of 10.0.16. Historical SDK references above retain their original verification meaning.

| Command or evidence | Result |
| --- | --- |
| `dotnet --version`; `dotnet --info` | SDK 10.0.116; host and installed .NET 10 runtime 10.0.16. |
| `npm ci --ignore-scripts` | Passed; four existing low npm advisories remain as documented in the quality guide. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet list Crucible.slnx package --include-transitive --no-restore` | Passed; no independently referenced CVE packages. |
| `dotnet list Crucible.slnx package --include-transitive --vulnerable --no-restore` | Passed; no known vulnerable packages reported by the configured NuGet source. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed. |
| `npm run lint` | Passed: Markdown, YAML and actionlint. Initial Markdown failure in the appended checklist headings was corrected before the passing run. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed; zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed; 1/1 smoke tests. |
| `dotnet src/Crucible.Cli/bin/Release/net10.0/Crucible.Cli.dll` with process-local host tracing | Passed; expected scaffold output, runtime 10.0.16 selected and CoreCLR loaded. Trace retained in ignored `artifacts/sdk-update-host-trace.log`. |
| `git diff --check`; final scope/portability review | Passed; only the SDK pin and this record changed. |

Independent read-only review found no actionable issues or missed active CVE references; it inspected the diff, restored assets and Release dependency metadata. It did not independently rerun the full checks or verify hosted CI.

Learning and limitations: checking SDK selection alone does not prove the deployed runtime is patched; inspect independent packages and actual runtime resolution. Framework-dependent installations outside this checkout still need runtime 10.0.16 or later, and any separately distributed self-contained application needs rebuilding/redeployment. No deployment was identified in this repository. The existing smoke test is not an exploit regression test. No architecture decision or unrelated package update was needed.

At the initial local handoff, changes were prepared on `feature/sdk-10.0.116` without a commit, publication, hosted CI, merge or YouTrack write. The user subsequently authorized committing, pushing and opening a draft PR. The branch was rebased onto updated `origin/main` at `bbb04a7`; the task-note conflict was resolved by retaining the complete newer CRU-13 record and appending this SDK record. The only delivery changes remain `global.json` and this record. After integration, locked npm installation, all Markdown/YAML/Actions lint, Release restore, C# format verification, Release build (zero warnings/errors) and solution tests (1/1) passed again. Record actual publication/check status in the PR/chat. Merge and YouTrack writes remain outside this authorization.

No task was assigned; ticket creation/evidence recording remains a maintainer follow-up. Suggested evidence handoff: updated the exact SDK pin to 10.0.116, verified runtime 10.0.16 execution, audited CI/publishing and direct/transitive dependencies with no further CVE references requiring changes, and passed all configured local checks; historical evidence was preserved and the existing four low npm tooling advisories remain.
