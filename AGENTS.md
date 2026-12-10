# Crucible engineering instructions

These instructions apply throughout the repository. Read the [README](README.md), [roadmap](ROADMAP.md), applicable nested instructions and `tasks/lessons.md` (if present) before changing the affected area. Follow higher-priority system/developer instructions and the user's explicit directions; repository guidance does not grant tool permissions.

Use the [agent workflow contract](docs/agent-workflows.md) for shared discovery, inputs/outputs, authority, ticket-state handling, evidence and failure/handoff mechanics. Its [scenario guide](docs/agent-workflow-scenarios.md) defines isolated behavioral verification; these documents inherit the rules below.

## Scope and planning

- Use the assigned YouTrack task's objective, scope, dependencies and acceptance criteria as the delivery contract. YouTrack project `CRU` is authoritative for backlog, status, dependencies, evidence and decisions; `tasks/todo.md` is an execution checklist, not a second backlog.
- Verify dependencies before implementation. If a required task or decision is unresolved, stop the dependent work, identify the blocker and required next action, and report it. Continue independent investigation or preparation when useful; do not bypass the dependency or claim completion.
- For work with three or more steps or architectural decisions, enter plan mode when available and write a checkable plan in `tasks/todo.md`. State expected behavior, affected boundaries, exclusions and verification evidence upfront. Give a brief scope/plan check-in before implementation; request an answer only when a required decision or permission is missing.
- Re-plan if new evidence invalidates the approach, scope or verification strategy. Fix root causes with the smallest coherent change; avoid speculative abstractions and unrelated cleanup. Pause on non-trivial changes to consider a simpler design before settling on an implementation.
- Delegate independent research, exploration and review to focused subagents when available. Give each one a single task and clear file ownership. Inspect their results and remain responsible for integration and verification.
- Stay within the current milestone. M0 establishes the engineering workflow; product implementation starts in M1. Later roadmap directions do not authorize new features or backlog creation.

## Architecture boundaries

- Keep the current dependency direction: `src/Crucible.Cli` references `src/Crucible.Core`.
- CLI owns command parsing, presentation and process exit behavior. Core owns reusable application orchestration and must stay independent of CLI UI, concrete infrastructure providers and deployment SDKs.
- Add infrastructure, provider and template projects only when an approved working vertical slice needs them. Keep provider-specific side effects behind boundaries required by that slice; do not invent empty projects or interfaces for future milestones.
- Preserve local-first execution. Cloud targets, resource costs and deployment constraints require the explicit authorization described in the roadmap and the delivery task.
- A change to an established boundary or contract requires the decision process below before dependent implementation proceeds.

## Worktree and change hygiene

- Inspect branch, worktrees and `git status` before editing. Preserve existing user changes; use an isolated worktree when the checkout contains unrelated work or concurrent tasks.
- Use a task-specific `feature/` branch unless the user requests another convention. In Codex desktop, use the host-configured worktree root with a `<task>/crucible` suffix and attach the checkout to the chat.
- Use repository-relative paths in committed documentation and evidence. Keep machine-specific checkout paths in the chat or local tooling state.
- Review the diff before committing. Stage only the task's files or hunks. Do not reset, clean, discard, force-push or delete another task's branch/worktree to make the checkout tidy.
- Keep generated build outputs, credentials and local environment files out of commits. Do not expose secrets in logs, fixtures or handoff notes.
- Keep commits and PRs scoped and traceable to the `CRU-*` task. Include only meaningful changes; avoid incidental formatting and line-ending churn. When authorized to open a PR, default to draft and describe behavior, scope and verification.

## Coding standard

- Use [Workleap .NET Coding Standards](https://github.com/workleap/wl-dotnet-codingstandards) as Crucible's C# coding standard. Prefer its conventions over a separate hand-maintained style guide.
- `Workleap.DotNet.CodingStandards` is pinned through `Directory.Packages.props` and applied privately to all .NET projects through `Directory.Build.props`. Follow [the quality guide](docs/quality.md) for deterministic formatting/lint commands, severity policy and tooling limitations.
- Workleap supplies C# formatting/conventions and analysis rules. Warnings are reported in development and treated as errors in Release/CI. Verify behavior when upgrading and keep the quality guide current; do not weaken quality gates merely to obtain a passing build.
- Keep the SDK pin in `global.json`, shared settings in `Directory.Build.props` and package versions in `Directory.Packages.props`. Workleap does not choose the target framework, language version, nullable settings or implicit usings; preserve these project choices unless the task requires a reviewed change.
- Keep non-C# formatting/lint policy explicit in repository configuration; Workleap does not cover those file types. Prefer automated formatting over manual style churn once tooling is configured.
- Justify any diagnostic suppression or configuration override at the narrowest practical scope. Explain the reason and when it can be removed; do not globally silence a rule for one exception.

## Tests and quality gates

- Plan verification alongside the change. Add tests for meaningful new behavior and bug regressions; test observable contracts, failure paths and boundary behavior rather than mirroring implementation. Documentation-only changes need link, consistency and whitespace review rather than artificial unit tests.
- Use fast, deterministic unit tests for isolated behavior. Use integration/lifecycle tests when correctness depends on real infrastructure; mocks alone do not prove deployment or teardown. Scope resource ownership and cleanup explicitly before tests with side effects.
- Use the pinned SDK and the existing xUnit v3 / Microsoft.Testing.Platform setup. From the repository root, the build/test baseline is:

  ```sh
  npm ci --ignore-scripts
  dotnet restore Crucible.slnx -p:Configuration=Release
  dotnet format Crucible.slnx --verify-no-changes --no-restore
  npm run lint
  dotnet build Crucible.slnx --configuration Release --no-restore
  dotnet test --solution Crucible.slnx --configuration Release --no-build
  git diff --check
  ```

- Run every configured check from the quality guide. The format check, Release analyzer build and Markdown/YAML checks cover different failures; do not describe one as proof that another passed. YAML checks cover parsing/formatting, not schema or workflow semantics.
- If runner inter-process communication is blocked by the environment, run the built test assembly directly using the matching configuration, for example `dotnet tests/Crucible.Core.Tests/bin/Release/net10.0/Crucible.Core.Tests.dll`. Record the blocked command and fallback result separately. The current smoke test proves assembly loading only.
- Review the final diff against acceptance criteria, compare before/after behavior when relevant, and verify fixes using tests or logs. Report exact commands and outcomes, including skipped or blocked checks. Never claim a check passed without evidence; do not treat unrelated failures as successful verification.
- Required CI build, test and lint checks must pass before merge once configured. Local checks do not prove CI or branch protection works. Keep implementation, local verification, review, CI and merge status distinct.

## Permissions and external writes

- Continue authorized local implementation, investigation, reversible fixes and verification without repeated permission requests. Authorization and constraints already given in the session remain in effect.
- Check existing authorization before writing to YouTrack or GitHub, publishing, deploying, incurring costs, sending messages, or performing destructive operations. Obtain approval for actions outside that authorization; a ticket reference alone does not authorize arbitrary external writes, merging or resource changes.
- Prepare the concrete diff, proposal or action details and complete independent verification before seeking final approval. Identify the action, target, impact and exact rule requiring approval. Tool approval restrictions still apply even when repository instructions permit the work.
- Read-only planning may propose future issues. Obtain approval before creating post-M0 backlog, as required by the roadmap. Do not expand a task, change roadmap scope or make an unresolved architectural choice implicitly.
- If required authorization or access is missing, hand off the exact blocked action and what is needed. Do not work around permission checks or silently substitute a different external action.

## Decisions and scoped instructions

- Follow [the ADR conventions](docs/adr.md) for choices that change project boundaries, public contracts, dependencies, deployment models or operational constraints. Record context, viable alternatives, rationale, consequences (including production implications), learning and revisit criteria.
- Link the ADR to affected delivery work. Work needing an unresolved decision depends on the ADR; an accepted decision records authorization for the choice, while implementation and verification remain on delivery tasks. Follow the existing ADR review/lifecycle rules instead of inventing parallel local records.
- Explain routine implementation decisions on the task without forcing an ADR for every edit. Honor explicit user choices and existing accepted decisions; document their rationale and revisit conditions when consequential.
- Add a nested `AGENTS.md` only in an existing subtree with materially different tooling, boundaries or verification needs. Keep it short, state its scope and inherit root rules. Do not duplicate this file or add empty instructions for speculative subtrees. Resolve conflicting guidance before changing affected code.

## Learning, completion and handoff

- Keep `tasks/todo.md` current and add a review section with acceptance evidence, decisions, verification results and unresolved risks.
- After a user correction, update `tasks/lessons.md` with the recurring pattern and a concrete prevention rule. Create it when needed; do not store secrets or turn it into a transcript. Review relevant lessons at the next session's start.
- Before declaring completion, account for every in-scope acceptance criterion. Fix failures within scope, or report the blocker and remaining work honestly. Ask whether the diff, tests and evidence would satisfy a staff engineer reviewing the task.
- Record extent, verification evidence and a brief learning debrief on the YouTrack task when that write is authorized. Otherwise prepare the exact handoff and state that the ticket update remains pending; do not mark the task complete without its required evidence.
- Handoff should identify the task, branch/worktree, changed behavior or guidance, checks and results, decisions/ADR links, risks, and next action. Distinguish a prepared change from an approved, published or merged change.
