# CRU-9: Root agent instructions and engineering standards

## Plan

- [x] Read CRU-9, its dependencies, the roadmap, ADR conventions and existing build/test setup.
- [x] Check scope before implementation: document Workleap as the selected standard; reserve analyzer, formatting and lint configuration for CRU-10.
- [x] Write root `AGENTS.md` and link it from the README.
- [x] Review the instructions against each acceptance criterion and the roadmap; independently review ambiguous or conflicting rules.
- [x] Verify local links, whitespace and documented build/test commands; record results and handoff.
- [x] Review the complete change for PR publication and confirm the branch starts from current `origin/main`.
- [x] Prepare the reviewed files for the requested commit, push and draft PR; report final publication status in the PR and chat.

## Specification

- Cover current architecture boundaries, ticket scope and blockers, planning and delegation, worktree hygiene, coding and testing, quality gates, permissions, ADRs, learning and handoff.
- Adopt https://github.com/workleap/wl-dotnet-codingstandards as requested. Distinguish standard selection from enforcement and retain existing SDK, nullable, implicit-using and central package settings.
- Keep YouTrack authoritative; use this checklist only for local execution. Reference existing ADR guidance instead of duplicating its lifecycle.
- Use only real project boundaries. Do not add speculative projects or nested instruction files.
- Preserve the original checkout's changes. Work in `feature/cru-9-engineering-standards` in the attached CRU-9 worktree.
- Do not change runtime behavior, install packages, configure CI or expand CRU-10/CRU-12 scope.

## Review and verification

### Acceptance review

| Requirement | Evidence |
| --- | --- |
| Architecture and scope | Root instructions preserve CLI -> Core, provider independence, vertical slices and M0 boundaries; roadmap unchanged. |
| Blocked tickets | Require dependency checks, stop dependent work and report the precise blocker/next action; independent preparation may continue. |
| Coding and tests | Workleap selected, CRU-10 enforcement clearly pending, shared project settings preserved; meaningful tests and exact build/test commands documented. |
| Worktree hygiene and permissions | Isolated attached worktree, task-only staging/diffs, preservation of user work, explicit treatment of existing authorization and external writes. |
| Significant decisions | Existing ADR guide linked; triggers, alternatives, consequences and revisit criteria required; unresolved decisions block dependent delivery. |
| Learning, handoff and nested guidance | Local checklist and correction lessons distinguished from authoritative YouTrack records; completion evidence and risks required; nested rules only for real differing subtrees. |

Independent subagent review reported no substantive correctness, scope or consistency findings. It checked the root instructions against `ROADMAP.md` and `docs/adr.md`, including actionable blocker, test, decision and external-write rules.

### Verification

All commands ran in the CRU-9 worktree using SDK `10.0.115`.

- `dotnet restore Crucible.slnx`: passed; NU1507 warned that the machine configuration exposes both `nuget.org` and `nugetRepository` without package source mapping.
- `dotnet build Crucible.slnx --configuration Release --no-restore`: passed, zero errors and three NU1507 warnings (one per project).
- `dotnet test --solution Crucible.slnx --configuration Release --no-build`: passed, one test, zero failed/skipped. No runner fallback was needed.
- Local Markdown link targets in changed documents: all exist.
- Trailing whitespace check on all changed documents and `git diff --check`: passed.
- Changes are documentation only. No package, runtime, test, CI or roadmap files changed. The existing test demonstrates only Core assembly loading; Workleap/analyzer/lint enforcement has not been verified or installed.

### Decision and learning

The user selected Workleap. Reusing its conventions avoids maintaining a separate C# rule catalog; an independent custom rule set would add duplication. CRU-10 will evaluate and pin the package, apply enforcement and document severities. Costs include resolving diagnostics and reviewing upstream changes when upgrading. Revisit if the pinned package conflicts with a demonstrated project requirement or no longer supports the selected SDK; justify narrow exceptions first. No new dependency or architectural boundary was introduced here, so no new ADR is required for this documentation change.

Learning: distinguish a selected policy from mechanical enforcement, and keep local checks, CI, review and merge evidence separate. Restore/build warnings can come from machine-level package sources; record them without changing unrelated configuration to hide them.

### Handoff and remaining delivery actions

- Task: CRU-9; branch: `feature/cru-9-engineering-standards`; checkout: `C:/Users/Alex/.codex/worktrees/cru-9/crucible`.
- Changes: root `AGENTS.md`, README onboarding link and this execution/review record.
- Local implementation and verification are ready for review. The user authorized review and PR creation; this record captures verification before publication. Final publication status is recorded in the PR and chat. A YouTrack update and merge remain separate delivery actions; record evidence on CRU-9 when authorized before marking the ticket complete.
- Follow-up stays in existing scope: CRU-10 handles Workleap package integration, formatting/analyzers/lint and severity enforcement; later workflow/CI tasks verify publication and merge gates.
- Open limitation: NU1507 package-source warnings remain; no claim is made that standards enforcement or CI gates passed.

Prepared YouTrack handoff: Established root engineering instructions covering architecture, ticket/dependency scope, planning/delegation, worktrees, Workleap coding conventions, tests, quality gates, permissions, ADR triggers, nested guidance, learning and handoff. Reviewed against roadmap and ADR conventions with independent review finding no substantive issues. SDK 10.0.115 restore and Release build passed (three NU1507 package-source warnings); Release test passed 1/1; local links and whitespace checks passed. Workleap enforcement is reserved for CRU-10. No runtime behavior or roadmap scope changed. Local changes are ready for review; publication/CI/merge remain pending.

### PR review

- Fetched `origin`; the branch base matches current `origin/main` with no divergent commits.
- Reviewed all three changed files, including the new root instructions and execution record, against the roadmap, ADR guide and project settings. No changes to runtime code or package configuration are included.
- Rechecked for an existing open PR from this branch before publication; none exists.
- Reviewed permission rules to ensure existing authorization carries forward and the instructions do not require repeated approval for already authorized local work or publication.
- A second independent review found no actionable issues. Final local link and whitespace checks passed for all three documents; unchanged runtime files do not require another build/test run.
