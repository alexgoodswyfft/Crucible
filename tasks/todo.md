# CRU-11: GitHub Actions build, test and lint gates

## Reporting revision

The user requested the existing `dorny/test-reporter` v3 action instead of custom TRX handling. Expected behavior: the `test-results` artifact produces a readable xUnit report in the workflow Summary on passing and failing test runs, without suppressing the original test failure. Use a separate artifact-reading `ci-report` job with `contents: read` and `actions: read`; summary mode keeps fork PRs read-only and avoids a default-branch-only reporting workflow. Pin v3.3.1 to its verified commit. Workleap, SDK/packages, deployment and remote protection remain unchanged.

- [x] Verify upstream action inputs, summary-mode permissions, artifact paths and version pin.
- [x] Remove the custom TRX validator and configure the existing reporter.
- [x] Update current documentation, PR description and lessons; distinguish superseded evidence below.
- [x] Verify real pass/fail TRX rendering, native zero-test failure, missing-report handling, lint and scoped diff; obtain independent review.
- [x] Commit/push to PR #5, verify hosted artifact parsing and readable Summary generation, and update publication evidence.

## Review corrections

- [x] Check current GitHub runner labels and explain the original OS pin.
- [x] Use `ubuntu-latest` for both jobs and update the runner guidance.
- [x] Remove machine-specific checkout paths from repository content; record portable-path and runner-selection lessons.
- [x] Run lint, inspect the correction diff and verify no machine-specific paths remain.

GitHub's runner image catalog confirmed that `ubuntu-latest` maps to Ubuntu 26.04 at review time. The original 24.04 choice avoided an automatic OS upgrade but had no demonstrated Crucible compatibility requirement. Both jobs now follow `ubuntu-latest`, with SDK/tool pins preserved. Machine-specific checkout locations and the local-only issue URL were removed; root instructions and `tasks/lessons.md` now require portable repository content. Full Markdown/YAML/actionlint checks passed, as did whitespace and machine-path scans. Independent review found no actionable issue in these corrections. Historical Ubuntu 24.04 container evidence remains explicitly historical; hosted Ubuntu 26.04 execution still awaits live CI verification.

## Planning status

Plan prepared December 9, 2026. The user subsequently requested subagent implementation and parent review, then authorized prerequisite reconciliation and continuation. CRU-10 and CRU-19 are now `Fixed`; local implementation and parent review are complete. The user has now authorized PR publication. CRU-11 ticket updates, remote protection and merge remain separate authorization boundaries. Delivery contract: YouTrack issue `CRU-11`. This checklist does not replace YouTrack's backlog or change CRU-11 status.

- Branch: `feature/cru-11-actions-gates`.
- Base: merged `origin/main`, `02bb92c20a780bd637ae54dbf72034b4b2dfa95d`.
- Expected behavior: every PR targeting `main` receives stable .NET and lint checks; failures stay visible, reports survive failed tests, and required checks prevent merging once protection is authorized and verified.
- Boundaries: CI configuration, workflow validation tooling and quality documentation. Preserve runtime behavior, CLI-to-Core dependency direction, framework/SDK settings and test framework.
- Exclusions: deployment, cloud credentials/resources, releases, product features, coverage gates, extra OS matrices, unrelated dependency upgrades and automatic merge.

## Preparation checklist

- [x] Read README, roadmap, instructions, quality guide, ADR conventions and prior execution evidence; no lessons file or applicable nested instructions exists.
- [x] Inspect branch/worktrees/status; create and attach an isolated task branch/worktree.
- [x] Read CRU-11, prerequisites and testing ADR; distinguish merged code from task/decision status.
- [x] Inspect remote Actions settings, history, visibility and protection using read-only requests.
- [x] Obtain focused independent investigation of the CI/reporting approach.
- [x] Prepare design, acceptance evidence, permission boundaries and current cost estimates.
- [x] Review the completed document for Markdown, links, consistency and whitespace.

## Dependencies and remote prerequisites

| Item | Observed evidence | Required next action |
| --- | --- | --- |
| CRU-6, explicit prerequisite | YouTrack `Fixed`; solution foundation present. | No blocker. |
| CRU-10, explicit prerequisite | Merged PR #4; parent recorded original/refreshed verification and debrief, set `Fixed` with user authorization and verified readback. | Resolved before implementation; no blocker. |
| CRU-19, related testing ADR | Parent recorded acceptance of existing xUnit v3/MTP, reviewer Alex, decision date December 9, 2026; set `Fixed` with authorization and verified readback. | Decision accepted before runner-dependent work; preserve its revisit criteria. |
| GitHub repository | `alexgoodswyfft/Crucible`, public, default `main`; authenticated access `ADMIN`. | Access is available; authorization remains separate. |
| Actions | Planning-time inspection: enabled, all actions allowed, read-only default token, PR approvals disabled, no workflows/runs then. The original PR workflow has since passed in run `48329585460`. | Keep permissions explicit and verify the new reporting job on the updated PR. The planning selected-actions request returned 409 because all actions were allowed, not because CI was blocked. |
| Protection | Classic protection returns 404, `Branch not protected`; rulesets and effective rules for `main` empty. | Configure only after explicit authorization; verify active rules and merge blocking. No protection is currently proven. |

Prerequisites were resolved before dependent implementation began. The user authorized those two specific YouTrack reconciliations; further YouTrack or GitHub writes are not implied.

## Implementation checklist

- [x] Resolve/recheck prerequisites, base and remote settings; give a scope check-in before coding.
- [x] Add `.github/workflows/ci.yml` with build/lint jobs and the dependent report job below.
- [x] Add reproducible actionlint validation with pinned version/integrity and documented local usage.
- [x] Enable bundled xUnit TRX output, native minimum-test-count enforcement, artifact upload and dorny reporting without changing runner/packages.
- [x] Update `docs/quality.md` and README as needed for CI commands, reports, check names, limitations and protection setup.
- [x] Run local positive/negative verification, restore probes and review the scoped diff.
- [x] Obtain independent implementation review; resolve findings.
- [ ] When publication is authorized, publish a draft PR and verify passing/failing runs and reports.
- [ ] Prepare exact protection settings from observed check contexts; obtain authorization before applying.
- [ ] Verify merge blocking and restored green checks; record remote blockers separately.
- [ ] When authorized, record extent, evidence, decisions, risks and learning on CRU-11. Keep implementation, review, CI, protection and merge status distinct.

## Workflow specification

One `CI` workflow with parallel `ci-dotnet` and `ci-lint` jobs plus dependent `ci-report`. The reporting job reads the current run's artifact after .NET success or failure. Propose all three as required checks once remote configuration is authorized. No matrix/aggregate job is needed for M0. Name steps separately to expose restore, format, analyzer-build, test, lint and reporting failures.

### Triggers, environment and permissions

- Trigger `pull_request` targeting `main` and `push` to `main`; omit feature-branch push duplication. Include documentation-only PRs; no required-workflow path filters or job skip conditions.
- Cancel superseded runs for the same PR; include workflow/event/PR identity in concurrency groups. Leave `main` push runs outside PR cancellation groups.
- Standard hosted `ubuntu-latest`, following GitHub's stable Ubuntu image, with no paid larger runner/container image. Record the actual image version in evidence. Pin an OS version only for a demonstrated compatibility requirement.
- Install exact SDK `10.0.115` from `global.json`, preserving disabled roll-forward. Pin Node `24.14.0`, already verified with repository tooling; log installed versions.
- Pin checkout, setup-dotnet, setup-node and upload-artifact to reviewed full commit SHAs with release comments. Resolve supported releases and verify SHAs during implementation; no floating tags/install scripts.
- Set `permissions: contents: read`; checkout `persist-credentials: false`. Use `pull_request`; no `pull_request_target`, secrets, PR comments or `checks: write`.
- Failure-propagating shell behavior; build/lint timeouts of 15 minutes and reporting timeout of five minutes. No `continue-on-error` or severity/audit overrides. Only reporting adds `actions: read` to download the artifact; all permissions remain read-only.
- Initially omit dependency caching. setup-dotnet caching expects NuGet lockfiles, which are absent; do not expand lockfile policy for speculative savings. Revisit measured restore duration before adding caches.

These choices follow [GitHub secure workflow guidance](https://docs.github.com/en/actions/reference/security/secure-use). Outside-contributor runs may need maintainer approval; record that prerequisite if encountered.

### .NET job and Workleap enforcement

Run the existing gates in order, stopping on failure:

```sh
dotnet restore Crucible.slnx -p:Configuration=Release
dotnet format Crucible.slnx --verify-no-changes --no-restore
dotnet build Crucible.slnx --configuration Release --no-restore
dotnet test --solution Crucible.slnx --configuration Release --no-build
```

Extend tests with verified report arguments below. Preserve private centrally pinned `Workleap.DotNet.CodingStandards` 2.0.9 on every project, Release compiler/analyzer/MSBuild warnings as errors and direct/transitive NuGet auditing. Keep framework, nullable and implicit-using settings. Do not add competing analyzer rules, suppress diagnostics or treat formatting as proof of the Release gate. See [pinned Workleap standards](https://github.com/workleap/wl-dotnet-codingstandards/tree/2.0.9) and [repository quality guidance](../docs/quality.md).

### Test reports

Use the bundled xUnit MTP reporter. Independent inspection of the existing CRU-10 Release assembly's help confirmed `--report-xunit-trx`, `--report-xunit-trx-filename` and `--results-directory`; no extra reporting package is proposed. Candidate command to verify with this exact SDK/solution:

```sh
dotnet test --solution Crucible.slnx --configuration Release --no-build \
  --results-directory "$PWD/artifacts/test-results" \
  --report-xunit-trx --report-xunit-trx-filename Crucible.Core.Tests.trx \
  --minimum-expected-tests 1
```

- Verify argument forwarding and actual output location before wiring upload. Avoid VSTest `--logger trx` and newer SDK report-layout assumptions.
- Use MTP's native `--minimum-expected-tests 1` policy; do not maintain a custom zero-test/TRX validator. One test project exists today; revisit unique paths when more modules appear.
- Upload only reports with seven-day retention after tests execute, including failures, excluding cancellation. Missing files fail upload/reporting; successful reporting never erases a failed test exit status.
- Use dorny/test-reporter v3.3.1 at verified commit `cfe4f467e06cc05e761e95598cef167f4cdde525`, artifact `test-results`, ZIP entry `Crucible.Core.Tests.trx`, parser `dotnet-trx`, expanded Actions Summary titled `xUnit Tests`, `fail-on-error: true` and `fail-on-empty: true`. No checkout, write permission or default-branch reporting workflow is needed. Its empty-input check covers missing report files; MTP enforces executed test count.
- Inspect the readable Summary, counters, test identity and failure details against logs and the retained artifact. Report success/failure, not only artifact existence.
- Do not silently fall back to direct assembly execution if CI solution tests fail. Use it diagnostically and record both outcomes separately. The current single smoke test proves assembly loading only.

See [xUnit MTP guidance](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) and [Microsoft reporting guidance](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-test-reports). Installed version help is authoritative for the proposed flags.

### Lint job

Run `npm ci --ignore-scripts`, `npm run lint` and actionlint. Preserve committed Markdown/YAML versions and lockfile. [actionlint](https://github.com/rhysd/actionlint) adds Actions-specific validation; Prettier alone does not validate workflow semantics.

Pin actionlint 1.7.12 via released platform archives with verified SHA-256 values recorded in a small cross-platform installer/check wrapper under `scripts`. Download to ignored local tool storage, verify before execution, and document Windows/Linux commands for the same version. Do not commit binaries or rely on runner-preinstalled versions. Pin optional ShellCheck/Pyflakes integrations if used; otherwise disable them explicitly and document the resulting scope.

Explain this developer-tool choice on CRU-11, including alternatives/revisit criteria. No product boundary changes. Reassess ADR requirements if scope expands. The existing low npm tooling advisory remains documented; do not claim a clean audit or force unsupported dependency updates.

## Verification plan

### Local evidence

- [x] Install pinned tooling; run actionlint against the real workflow.
- [x] Run all quality-guide commands: locked npm install, Release restore, C# format, Markdown/YAML lint, Release analyzer build, solution tests and `git diff --check`.
- [x] Check tool versions, effective Workleap CI/Release properties and exact report invocation/output/counters.
- [x] Temporarily introduce C# whitespace, a Workleap banned API, Markdown/YAML errors, an invalid workflow expression and a failing assertion in the isolated worktree. Verify each intended gate exits nonzero with the expected diagnostic; keep probes independent enough to reach their gate.
- [x] Verify failed-test TRX and missing-report detection. Restore probes exactly; rerun affected gates and final suite.
- [x] Review relative links, action SHAs, tool checksums, permissions, credentials, whitespace and final scope.

### Authorized remote evidence

| Acceptance criterion | Required evidence |
| --- | --- |
| Representative PR validated | Draft PR #5 targets `main`; original run `48329585460` passed both initial contexts. Record the updated SHA, runner/tool versions and all three contexts after the reporting revision. |
| Passing results/reports verified | Green jobs; download/inspect artifact and verify assembly-loading test/counters, retention and URLs. |
| Failing check visible | Authorized temporary PR commits with a failing assertion and representative lint/Workleap violations; capture failed jobs/steps and failed-test report. Restore via follow-up commits, without force-push. |
| Failure blocks merge where configured | After protection authorization, read active rules and inspect PR mergeability with a failing required check. Distinguish CI blocking from draft status, conflicts or review requirements. Never attempt a merge as a test; separately authorize marking ready if needed for observation. |
| Passing behavior restored | Probes removed; final SHA's jobs and report verified. `main` push verification follows an independently authorized merge. |
| Remote prerequisites recorded | Publication/protection authorization, contributor run approval, active rules and admin bypass. Without authorized protection, leave merge-blocking evidence pending. |

### Proposed merge protection

After checks exist, prepare a classic protection rule for `main`; there were no classic rules or rulesets at inspection. Preserve any policy introduced meanwhile. Require PRs with zero additional approval-count requirements, observed `ci-dotnet`/`ci-lint`/`ci-report` contexts from GitHub Actions, current branches and administrator enforcement. Disallow force pushes/deletion. Do not add review-count, signing or merge-queue policies implicitly.

Read back exact rule/check source. [GitHub protection guidance](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches) explains admin bypass defaults and unique check names. Public repositories support protection on Free; recheck plan eligibility if visibility changes.

No protection change is authorized now. Present concrete target/settings/impact before requesting remote-administration authorization under repository permissions rules. Existing admin capability is not approval.

## GitHub Actions cost overview

Checked December 9, 2026; USD, excluding taxes and plan subscriptions. Account plan, remaining allowance and budgets were not inspected. No runs exist to measure Crucible duration.

### Current public repository

Expected CI compute: **$0/month** on standard hosted runners. Public standard runners are free; larger runners are billed. Proposed CI uses standard Ubuntu. Source: [Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions).

Keep only small TRX artifacts for seven days; omit caches initially. Storage should be negligible; measure after first runs. Shared artifact/Packages overage is $0.25/GB-month; cache has a separate 10 GB/repository allowance and $0.07/GB-month overage. Storage accrues over retained time. Source: [storage pricing](https://docs.github.com/en/billing/concepts/product-billing/github-actions#storage-pricing).

### If the repository becomes private

Standard baseline rates: Linux x64 $0.006/minute, Windows $0.010/minute, macOS $0.062/minute. Each job rounds up to a whole minute. Parallelism reduces elapsed time, not summed billed minutes. Source: [runner pricing](https://docs.github.com/en/billing/reference/actions-runner-pricing).

| Owner plan | Shared monthly included compute | Linux-only equivalent at $0.006/min | Artifact allowance |
| --- | --- | --- | --- |
| Free, personal or organization | $12 | 2,000 minutes | 500 MB |
| Pro, personal | $18 | 3,000 minutes | 1 GB |
| Team | $18 | 3,000 minutes | 2 GB |
| Enterprise Cloud | $300 | 50,000 minutes | 50 GB |

Owner allowances are shared with other eligible compute; equivalents assume the full allowance remains available. Source: [included usage](https://docs.github.com/en/billing/reference/product-usage-included).

Illustrative **10 summed billable Linux job-minutes/run**, including PR updates, reruns and post-merge runs in the run count. This is an assumption, not measured duration:

| Runs/month | Job-minutes | Gross private compute | Private Free overage | Private Pro/Team overage | Public standard compute |
| --- | --- | --- | --- | --- | --- |
| 100 | 1,000 | $6 | $0 | $0 | $0 |
| 500 | 5,000 | $30 | $18 | $12 | $0 |
| 1,000 | 10,000 | $60 | $48 | $42 | $0 |

Private overage: `max(0, rounded job-minutes * runner rate - remaining included compute)`. Storage is separate; additional platforms use their own rates.

Recommended controls: standard Linux for M0, PR cancellation, timeouts, no duplicated feature-push runs, short retention, and a stop-usage budget if paid usage is later allowed. Alerts alone do not cap spending; budget exhaustion may block private CI. No billing settings changed. See [budget guidance](https://docs.github.com/en/billing/how-tos/set-up-budgets).

## Planning review and handoff

- Initial research supported two jobs and bundled reports; the user subsequently requested readable reporting through the existing dorny action. The reporting revision above is the current design.
- At planning time CRU-10 and CRU-19 were unresolved; the parent reconciled both with explicit authorization before dependent implementation. Their former status must not be read as a current blocker.
- Planning verification below remains historical evidence for the plan document. Current implementation evidence is recorded separately at the end.
- CRU-11 YouTrack updates and protection remain pending authorization. PR publication was authorized, the initial hosted workflow passed, and verification of the reporting revision will use that same PR. Expected public compute cost is zero on the selected standard runners.

### Completed planning verification

- Independent plan review: no actionable findings. Confirmed the two-job design, Workleap policy, reporting approach, dependency distinctions and remote evidence boundaries.
- Pinned Markdownlint 0.24.2: passed, six Markdown files, zero issues. Used the existing matching installation from the prior task without changing dependencies.
- Relative Markdown link target exists; cited upstream Workleap tag, actionlint release and current GitHub pricing/budget documentation were checked. Reviewed scope and cost arithmetic.
- `git diff --check`: passed. Only `tasks/todo.md` changes; no commit or external write performed.
- .NET build/test, workflow execution and protection verification were not run for this planning-only document change. They remain implementation acceptance work above.
- Learning: merged prerequisite code and authoritative task/ADR acceptance are separate evidence. Public standard-runner compute pricing differs from private usage; measure total job-minutes, not parallel elapsed time, when estimating private costs.

## Prerequisite verification before implementation

The user approved the plan and requested subagent implementation followed by parent review. Initially both prerequisite records were still `Submitted`; implementation paused while the agent refreshed baseline evidence. The user then explicitly approved the reconciliation described below. The parent recorded the evidence/decision, set both records to `Fixed` and verified readback before unblocking implementation.

### Refreshed baseline evidence

The host now has SDK 10.0.116 only. The first `dotnet --version` and Release restore attempt failed because `global.json` pins 10.0.115 with roll-forward disabled. The agent installed 10.0.115 using Microsoft's official non-admin install script into ignored `artifacts/dotnet-sdk`; `global.json` and machine-wide SDK settings remain unchanged. Subsequent commands used that installation through process-local `PATH` and `DOTNET_ROOT`.

| Command/check | Result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages installed, four existing low audit entries reported. |
| `npm run lint` | Passed; six Markdown files, no maintained YAML yet. |
| `dotnet --version` using the task-local installation | 10.0.115. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed, zero warnings/errors. |
| Planned solution test command with `--results-directory`, `--report-xunit-trx` and `--report-xunit-trx-filename` | Passed 1/1; zero failed/skipped. No direct-assembly fallback needed. |
| `artifacts/test-results/Crucible.Core.Tests.trx` inspection | Parseable TRX; total/executed/passed 1, failed 0; identity matches `FoundationTests.CoreAssemblyCanBeLoaded`. |
| Effective Release MSBuild properties | Warnings-as-errors and code-style enforcement true; `AnalysisLevel=latest-all`; NuGet audit true, mode all, level low. |
| `git check-ignore artifacts/dotnet-sdk/dotnet.exe` | Confirmed ignored. |
| `git diff --check` before evidence update | Passed; only this checklist was modified. |

These are refreshed local baseline/reporting checks, not CRU-11 workflow or protection proof. Original CRU-10 negative-probe and independent-review evidence remains in the merged PR and prior checklist history; those probes were not repeated during this prerequisite refresh.

### Authorized prerequisite updates

CRU-10 was set to `Fixed` after the parent recorded the following evidence and learning with authorization:

> Merged in PR #4 at `02bb92c20a780bd637ae54dbf72034b4b2dfa95d`. Workleap 2.0.9 is centrally pinned/private on all .NET projects; existing framework/compiler choices and Release warnings-as-errors/auditing are preserved. Locked Markdown/YAML tooling and deterministic check/fix commands are documented. The original delivery evidence proves targeted C# format, Workleap analyzer, Markdown and YAML failures and includes independent review. Refreshed local verification on December 9, 2026 passed locked npm installation, lint, pinned-SDK Release restore, C# format, Release build with zero warnings/errors and solution tests 1/1. Exact xUnit TRX reporting also passed. Four documented low dev-only npm audit entries persist; no unsupported override was introduced. The host's missing SDK pin was resolved with an ignored task-local installation, without changing `global.json`. Learning: formatting and analyzer builds establish different gates; restored failure probes and exact tool versions matter. GitHub CI and merge protection remain CRU-11 work.

CRU-19 was set to `Fixed` after the parent recorded the following accepted decision with authorization, preserving alternatives/consequences/revisit criteria:

> Accepted: retain xUnit v3 using `xunit.v3.mtp-v2` 4.0.0 and Microsoft.Testing.Platform 2.4.0, with runner selection in `global.json` and versions centralized in `Directory.Packages.props`. Reviewer: Alex (maintainer). Decision date: December 9, 2026. The pinned SDK 10.0.115 solution command now passes the assembly-loading smoke test and bundled xUnit TRX output locally. This supports retaining the existing choice; live GitHub Actions pass/fail/report behavior remains delivery evidence for CRU-11. The original named-pipe observation remains historical evidence, and its CI/reporting/tool-integration revisit criteria remain applicable. Acceptance records the decision, not completion of CI implementation.

### Remaining work

- [x] Hand the plan to an implementation subagent and prepare refreshed prerequisite evidence.
- [x] Receive prerequisite reconciliation authorization and verify resolved records before dependent work.
- [x] Implement the CI plan after that gate is resolved.
- [x] Have the parent review the implementation and its verification evidence.

The prerequisite preparation itself changed only this document and ignored verification artifacts. The parent subsequently performed only the specifically authorized prerequisite issue updates. Local CI changes followed that resolution.

## Historical initial implementation and evidence

The following evidence describes the original implementation at `9150474`, before the user requested the existing reporting action. Its custom validator was removed in the reporting revision; those validation commands are historical and are not current repository instructions.

### Scope and decisions

- Added `.github/workflows/ci.yml`, `scripts/Invoke-ActionLint.ps1` and `scripts/Test-TestReport.ps1`; integrated Actions validation into `npm run lint`, documented PowerShell indentation, and updated README/quality guidance. No C# source, test implementation, SDK pin, package graph or Workleap settings changed.
- Two jobs retain separate step diagnostics, standard Ubuntu, read-only token, nonpersistent checkout credentials, exact SDK/Node and action SHAs, PR-only cancellation, no caches, no conditional required jobs and no failure bypass.
- The test step deletes only its expected previous TRX before execution. Report validation/upload run after success or failure, not cancellation/skips; uploading never replaces the original test failure. Structural validation rejects missing/empty/malformed/zero-execution reports while retaining valid failed-test reports for diagnosis.
- actionlint uses one cross-platform PowerShell wrapper and pinned release archives/checksums in ignored storage. It verifies each invocation and re-extracts to avoid trusting an altered cached binary. Explicitly disabled optional external linters keep behavior independent of host-installed ShellCheck/Pyflakes. Published Windows/Linux x64/arm64 digests were compared with release checksums.
- Chose bundled xUnit reporting over a new package or privileged publisher. Chose two direct required checks over a matrix or aggregate job. These are scoped developer-tool decisions; no product boundary, deployment model or public contract changed. Revisit caches, additional report modules, optional linters and tool pins when concrete needs arise.

### Negative verification

All probes ran in this isolated worktree. C# source, tests, workflow and cached archive were restored byte-for-byte in `finally` blocks. Temporary Markdown was removed by its explicit path. Probe logs/results remain ignored under `artifacts/cru-11-probes`.

| Temporary probe | Observed result |
| --- | --- |
| Extra C# invocation whitespace | Format exit 2, `WHITESPACE`. |
| Workleap-banned `DateTime.Now` | Release build exit 1, `error RS0030`. |
| Malformed Markdown heading | Lint exit 1, `MD018`. |
| Workflow YAML spacing mismatch | YAML format exit 1. |
| Malformed workflow YAML | YAML parse exit 2, `SyntaxError`. |
| Undefined Actions expression context | actionlint exit 1, undefined-variable diagnostic. |
| Incorrect expected assembly name in smoke test | Tests exit 2; failed-test TRX produced, passed 0/failed 1. |
| Structural validation of the failed-test report | Exit 0, preserving its uploadability; test invocation still failed. |
| Missing/empty/malformed/zero-execution report | Each validation exit 1 with the expected reason. |
| Corrupted cached actionlint archive | Lint exit 1, checksum mismatch before extraction/execution. |

`git diff -- src tests` is empty after restoration. Final Release build/test below replaces the failing probe binaries and report.

### Final local verification

All configured gates passed after restoring probes, using SDK 10.0.115 from the task-local installation, Node 24.14.0 and npm 11.11.1. The final build/tests also ran with process-local `GITHUB_ACTIONS=true`; this tests Workleap's CI detection locally and does not represent an actual hosted run.

| Command/check | Final result |
| --- | --- |
| `npm ci --ignore-scripts` | Exit 0; locked 89-package installation, four documented low audit entries remain. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Exit 0, all projects current. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Exit 0, unchanged. |
| `npm run lint` | Exit 0; six Markdown files, workflow YAML formatting and actionlint 1.7.12 all pass. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Exit 0, zero warnings/errors with CI detection enabled. |
| Solution test command with exact TRX arguments above, after deleting its old report | Exit 0, 1/1 passed, zero failed/skipped; new report generated. |
| `pwsh -NoProfile -File scripts/Test-TestReport.ps1` | Exit 0; total/executed/passed 1, failed 0. |
| CI/Release MSBuild property inspection | ContinuousIntegrationBuild, compiler/MSBuild warnings-as-errors and code-style enforcement true; NuGet audit true/all/low. |
| Relative documentation link targets and scoped source/settings diff | All targets exist; no C# source/test, SDK/framework, central package or lockfile changes. |
| `git diff --check` | Exit 0. |

No valid-input/failure-probe result is being substituted for hosted CI, artifact delivery or protection evidence. The known low dev-only npm advisory remains the documented tooling risk.

### Parent review checkpoint and Linux verification

The parent completed the initial review of all eight intended changed/new files against the plan, Workleap policy and CRU-11 acceptance boundaries. No actionable findings were reported then. Reviewed action metadata at the pinned SHAs, test failure/report conditions, report freshness, installer integrity, permissions, triggers and documentation. Inspected the negative-probe manifest and analyzer/failing-test logs, and confirmed runtime/test source, SDK, central props and lockfile remain unchanged. Relative document links and whitespace passed. The user subsequently identified the runner-selection and machine-path corrections recorded above. Final suite already exercised GitHub Actions CI detection locally, so an identical extra build was not needed.

The parent independently tested both scripts in local Docker using Ubuntu 24.04.5 LTS and PowerShell 7.6.11, with an isolated snapshot mounted read-only. Linux actionlint 1.7.12 download, checksum verification, extraction and original workflow validation passed; the passing TRX validator also passed with 1/1. The container used `mcr.microsoft.com/dotnet/sdk@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd` (10.0.405-noble), solely to supply Linux/PowerShell, and exited 0. This is not evidence of a 10.0.115 build, Ubuntu 26.04 execution or hosted GitHub execution. Both scripts remain unchanged from that tested snapshot; the workflow runner label was subsequently changed to `ubuntu-latest` during review corrections.

### Remaining acceptance work

At local verification handoff, no CI publication/run, artifact upload/download on GitHub, required-check configuration, merge-blocking observation or merge had occurred. The user subsequently authorized opening a PR. The reviewed change is prepared for commit, push and draft PR creation; publication and live-check results are recorded in the PR and chat. CRU-11 is not fully accepted until its remaining evidence is verified. Remote protection, issue updates and merge still need separate authorization.

### PR publication preparation

- [x] Confirm the branch base matches fetched `origin/main`; no existing open PR or remote task branch was found.
- [x] Review the final scoped diff, including runner and portable-path corrections, against the completed local evidence.
- [x] Prepare an authorized draft PR with behavior, validation and outstanding live/protection verification clearly separated.

## Reporting revision verification

- Original PR #5 run `48329585460` passed both hosted checks. Its downloaded `test-results` artifact contains `Crucible.Core.Tests.trx` at the ZIP root, confirming the action's configured path. That run established artifact delivery, but it had no readable report.
- Verified the dorny v3.3.1 tag's peeled commit, reviewed its summary/Check Run branches and artifact provider, and selected summary mode with read-only permissions. This follows the user-selected tool; no product architecture or NuGet dependency changed.
- Executed the pinned action's bundled JavaScript locally with runner-style inputs and a precreated summary file, using actual passing and failing TRX data. Passing report exited 0; failed report exited 1 while producing readable Markdown containing the test name, assertion message and stack trace. Missing/malformed report inputs each exited 1. The local test used file input rather than artifact download; the hosted job must verify artifact mode and rendered presentation.
- The exact solution invocation with `--minimum-expected-tests 1` passed 1/1 on SDK 10.0.115. Selecting a nonexistent test class exited 8 with the native minimum-test-count/no-tests diagnostic. No source edits or custom parser were needed.
- Markdown/YAML/actionlint and whitespace checks passed after replacing the workflow steps. Historical custom-validator probes above are superseded, not evidence that the new reporting job has run.
- Independent revision review found no actionable workflow issue. Corrected its two stale planning-time status statements so they no longer conflict with the successful original hosted run. No protection changes or YouTrack writes are authorized by this reporting revision.
- Published revision `2e64641` to [PR #5](https://github.com/alexgoodswyfft/Crucible/pull/5). [Hosted run `48361177518`](https://github.com/alexgoodswyfft/Crucible/actions/runs/48361177518) passed `ci-dotnet`, `ci-lint` and `ci-report` on Ubuntu 26.04. The report job used read-only permissions, downloaded the current run's artifact, read its TRX and successfully wrote the expanded `xUnit Tests` Summary: 1 passed, 0 failed, 0 skipped, with the test identity and durations. Its logs confirm the generated report content. A signed-out browser confirmed job success but did not expose the rendered Summary body; authenticated UI inspection was unavailable in that browser session. The run link is the reviewer-facing report location.
- Current docs point to the workflow Summary and retained artifact; the obsolete custom validator is deleted. Hosted deliberately failing-test/fork-PR scenarios, required-check enforcement, merge-blocking observation and merge remain separate CRU-11 acceptance work. Local failing-report and no-tests evidence does not claim those hosted scenarios passed.
