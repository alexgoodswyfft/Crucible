# CRU-14: Ticket implementation skill

## CRU-26 service creation and registration

### CRU-26 scope and verification plan

Source `e1e281858c8221aee31306a729a472ae63c31a94` on clean branch `feature/cru-26-service-create`. On December 15, 2026, YouTrack showed CRU-23, CRU-24 and CRU-25 Fixed and CRU-29 and CRU-30 accepted. CRU-26 is the first unfinished CRU-22 task. CRU-27 and CRU-28 require accepted CRU-26.

A valid `service create` renders the existing `aspnet-api` assets and appends a normalized schema-1 service declaration. CLI owns grammar, output and exits. Core owns declaration validation, rendering, filesystem ownership and manifest replacement. Generated test acceptance and red/green proof, hosted HTTP walkthrough, deployment and crash recovery are outside this task.

- [x] Refresh the live dependencies, accepted decisions, source revision and existing CRU-22 plan.
- [x] Wire the approved CLI grammar and results, reusing the shared parser policy.
- [x] Reuse validation and discovery, preflight the exact bounded candidate, render bounded embedded assets and publish output before replacing the manifest.
- [x] Verify CLI behavior, byte preservation, candidate-size boundaries, owned rollback, cancellation, indeterminate outcomes and cleanup failures.
- [x] Generate and Release-build a standalone API outside the checkout. Run the complete repository checks and independently review the final diff.
- [x] Record acceptance evidence and any remaining publication and ticket actions.

### CRU-26 review and acceptance evidence

- Base `main` returned usage exit 2 for the proposed create invocation. The implementation initialized a standalone workspace, generated `catalog-api` with the packaged `aspnet-api` template, and validated the resulting manifest. Clean success printed `Created service: catalog-api (services/catalog-api)`. Exactly 13 source and configuration files existed before restore. Process tests also exercised a custom destination with a different name, checked project identifiers and references, and confirmed exact appended manifest bytes and preservation of service order.
- Process tests exercised name, case, template, duplicate identity, workspace, path, overlap, occupancy and command grammar failures. They checked diagnostic exits and compared original and unrelated bytes. Linux verified symlink rejection at the destination and a parent. A real Windows junction probe returned `CRU-PATH`/1 and preserved the manifest and target bytes.
- The complete normalized candidate passed at exactly 1,048,576 bytes and read back through the real CLI. One-byte overflow, normalization-only overflow and append-only overflow produced `CRU-SCHEMA`/1 with original bytes and directory contents preserved. A controlled overflow probe also verified that resource rendering had not begun.
- Core fault tests covered unusable template resources, partial staged and candidate writes, detected intervening edits, registration failure after publication, observed precommit cancellation, confirmed registration after late cancellation or a replacement error, unreadable or changed manifest readback, cleanup warnings, retained paths and occupied retries. Boundaries with a confirmed original keep original bytes. A confirmed candidate retains the generated service. An indeterminate result retains and reports owned paths. Rollback uses explicit file ownership and nonrecursive directory removal. Recovery covers ordinary single-writer failures. Process crashes and racing writers remain outside the contract.
- Generation uses embedded source and filesystem operations. Restore and build ran separately in generated directories outside repository ancestry on Windows and Linux: `dotnet restore Service_catalog_api.slnx -p:Configuration=Release` and `dotnet build Service_catalog_api.slnx --configuration Release --no-restore` passed with zero warnings and errors on SDK 10.0.116.
- Independent review prompted lazy enumeration of missing parent paths, an early platform path-length diagnostic and rejection of inconsistent directory casing in rendered assets. Regression tests cover an overlong nested path and case-colliding template directories. Re-review confirmed both corrections.

### CRU-26 verification and handoff

Windows SDK 10.0.116 passed `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check`. Release built with zero warnings or errors. The suite passed 210 tests with 14 platform skips and zero failures. npm reported the four documented low-severity tooling advisories. The isolated Linux runner with the same SDK passed the restore, format, Release build and test commands. Linux passed 223 tests with one Windows-only skip and zero failures.

Keep the output-first, manifest-last order while the local single-writer contract holds. Revisit the commit model if concurrent writers, durable crash recovery or additional template sources become requirements. Generated behavioral and HTTP evidence belongs to CRU-27 and CRU-28.

Local source and verification are ready for publication review. The proposed draft is **CRU-26 Create and register API services**, with base `main` and head `feature/cru-26-service-create`. Draft publication, hosted CI, merge and the YouTrack evidence and acceptance actions remain pending. CRU-27 and CRU-28 require accepted CRU-26.

### CRU-26 PR review corrections

- The original head could publish a Linux service whose staging paths were usable but whose final project paths were too long. The manifest validated even though MSBuild could not load the projects. Creation now checks every rendered final path before staging. A Linux regression verifies an actionable `CRU-PATH` and preservation of the original workspace.
- Service creation help and parse errors now show `--template <id>` in the usage line, matching CRU-29. Process regressions exercise the approved output and exit behavior.

## CRU-24 read-only workspace validation

Source `b17b2cbf7dfa9ebb9791cf90fbc5e5af884737ee`. YouTrack confirms CRU-23 is Fixed and CRU-29 is accepted. The accepted D1 contract supplies all behavior. CRU-24 has no children and adds no backlog.

- [x] Add a read-only Core validator for the selected workspace. Reuse workspace root and link inspection. Bound the manifest read at the inclusive 1 MiB limit, validate strict UTF-8/JSON at depth 32, then classify version, schema, identities, path declarations and existing directories in D1 order.
- [x] Wire `validate [--workspace <directory>]` through the existing root parser and diagnostic handling. Use the selected absolute directory, invariant service count and the approved stdout/stderr and exit behavior.
- [x] Verify approved fixtures and file preservation, grammar and selection, syntax/compatibility/schema/semantic precedence, byte and depth bounds, component containment/overlap, missing and inaccessible inputs, exact casing, and links on Windows and Linux with Core and actual CLI runs.
- [x] Close the Linux special-file gap found during review. Open the manifest without waiting for a pipe writer, reject non-seekable inputs as CRU-IO, and verify the real Linux CLI returns promptly with the pipe and directory contents preserved. Confirm one-based text columns for malformed and duplicate JSON after multibyte characters.
- [x] Run the complete local quality baseline, review the exact proposed revision independently, and retain exact check results and remaining limits.
- [x] Publish the scoped draft against `main` when authorized, verify hosted CI for the reviewed head, and obtain any outstanding merge and YouTrack acceptance authorization.

Service generation, manifest writing/migration, provisioning and additional schema fields remain outside this task. Revisit strict schema compatibility when a reviewed M1 successor actually needs a field or migration.

### CRU-24 review and verification

- Core and actual CLI tests accept the empty and one-API fixtures and preserve the original manifest bytes. Explicit workspace selection works with relative, absolute, spaced, option-shaped and Unicode paths. Validation reports the absolute path and service count. The base returned usage exit 2 for `validate`; this change returns 0 for the same valid fixture and leaves its SHA-256 unchanged.
- Tests distinguish syntax, version, schema, identity, path and I/O errors. They verify phase precedence, decoded duplicate keys, Unicode columns, strict UTF-8 and an optional BOM, the inclusive byte limit and maximum depth. Failures preserve bytes and directory inventory. Missing inputs stay missing.
- Component tests cover exact casing, non-overlapping prefixes, equal and nested paths, traversal, missing directories and ordinary files in place of directories. Linux tests exercise links including dangling and unregistered entries. Windows process probes exercised workspace, ancestor, manifest, service-parent and dangling service-leaf junctions. The Windows locking test and a Linux non-root permission-denial probe verified unreadable files.
- Independent review reproduced a Linux named-pipe hang and inaccurate columns after multibyte JSON characters. The fixes open Linux manifests without waiting for a pipe writer and report one-based character columns. Review reproduced prompt FIFO rejection and verified that the FIFO remained in place. Automated regressions cover these findings, and re-review found no actionable issues.
- SDK 10.0.116. `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check` passed. Windows passed 134 tests with 12 Linux or Unix skips. Isolated Linux Release build/tests passed with 145 tests and one Windows sharing skip. Both Release builds had zero warnings and errors. npm reported four documented low-severity tooling advisories.
- Strict schema-1 fields expose typos immediately. Even an optional field requires a compatibility decision. Revisit migration once a reviewed schema revision needs to read or convert existing workspaces. The accepted contract is CRU-29. Workspaces on platforms beyond Windows and Linux have no delivery verification here.

### CRU-24 authorized closeout

- [x] Activate a separate update-restriction ruleset for `main`. Verify the repository admin role is eligible to bypass only through pull requests.
- [x] Set the existing Main ruleset to zero approving reviews and remove its unconditional admin bypass. Verify its PR, required CI, deletion and force-push settings from GitHub.
- [x] Address the new PR review finding about repeated sibling scans. Preserve first-error ordering and exact casing, then compare 1,000, 4,000 and 12,000 registered Linux directories before and after the fix.
- [ ] Verify PR #17 eligibility, review the final head and all hosted checks, merge through GitHub, and verify the merged tree and post-merge CI.
- [ ] Record the completed verification on CRU-24, set Fixed and read back the state and evidence.

- December 15, 2026 closeout review reproduced repeated directory scans on Linux for valid sibling services. The fix enumerates each entered parent once and keeps only matches for declared children. Exact spelling, no-follow checks and manifest-order diagnostics were independently reviewed. A regression fixture covers a casing error before a later missing sibling. A shared-parent Windows junction probe returned the expected field error and preserved the manifest.
- In the same Linux SDK 10.0.116 container, 1,000, 4,000 and 12,000 sibling directories took 337, 2,617 and 19,544 ms on the original PR head, and 61, 87 and 178 ms after the fix. Each run returned the same success result and preserved the fixture hash. The largest manifest was 817,812 bytes. The revised suites passed 135 tests on Windows and 146 on Linux, with 12 and one platform-specific skips respectively.
- GitHub reported the `Main` and `Merge access` rulesets active. The Main ruleset kept its required PR, CI, force-push and deletion rules, with zero approvals and an empty bypass list. The update restriction applies to `main` with a repository-admin exception only through pull requests.

## CRU-23 safe workspace initialization

Source `4e8760b411ebe05f1ba083714c7e2f14dfabaefc`. YouTrack confirms CRU-18 complete and CRU-29 accepted. Use the root parser and exact CLI-only System.CommandLine pin already on main.

- [x] Wire `crucible init [<directory>]` into the existing parser. Cover implicit cwd, a quoted relative path, absolute path, end-of-options, help/version and grammar output/exit behavior through real CLI processes.
- [x] In Core, resolve the workspace with platform path semantics and inspect each ancestor before accessing its descendants. Reject non-directories, missing paths, links/reparse points and occupied targets. Write only exact schema-1 empty manifest bytes with create-new semantics. If writing fails after ownership, delete only that new file or report retention.
- [x] Add Core and actual CLI coverage for exact bytes and file inventory, repeat/conflict, missing/file/invalid targets, links including ancestors, and an injected partial-write failure. Observe Linux and Windows where available and document any permission limits.
- [x] Run the full local quality baseline.
- [x] Independently review the scoped diff.
- [ ] Verify the draft PR against main and observe hosted CI.

Manifest reading/validation, service generation, layout changes and concurrency or crash recovery are outside CRU-23.

### CRU-23 review and verification

- CLI tests proved the exact empty manifest bytes, the single-file output inventory, default and explicit workspace selection, and success output. A second initialization returned `CRU-CONFLICT` with identical saved bytes.
- Missing and non-directory targets returned `CRU-IO`. The empty path returned `CRU-PATH`. Existing hidden and ordinary fixture files retained their original bytes. Help, version, `--`, disabled response-file expansion, case, unknown options and excess arguments were exercised against the pinned parser. The init argument validator rejects option-shaped operands before `--`, which the library otherwise binds as string arguments.
- Core tests injected I/O failure after opening and writing to the new file. The owned incomplete manifest was removed and the unrelated sentinel survived. Observed pre-completion cancellation also rolled back the owned file. Create-new semantics prevent overwriting an existing manifest. This is ordinary failure cleanup for a trusted single-writer workspace.
- A separate Windows run of the built CLI rejected a junction target, junction ancestor, dangling junction and manifest junction with `CRU-PATH` and preserved the link targets. A non-inherited ACL denying file creation produced `CRU-IO`, leaving the directory empty. The probe restored the ACL and removed its owned fixture.
- SDK 10.0.116 on Windows. `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check` passed. Release reported zero warnings/errors. Tests passed 39, with four Unix symlink cases skipped locally. npm reported four documented low-severity tooling advisories.
- Independent review found no actionable issues and reproduced the full local quality baseline in an isolated snapshot.
- Revisit the one-file layout if an approved schema migration, additional workspace state or a supported linked-workspace use case needs it. Manifest validation is CRU-24.

## CRU-25 template discovery delivery

Source: `4a80e3ff4454974743db9f8b5444f20bab2f63b4`. CRU-18 is Fixed. The accepted CRU-29 and CRU-30 contracts are on main. CRU-25 can proceed independently of the CRU-21 workspace track.

- [x] Bundle `aspnet-api` 1.0.0 and its 13 concrete source/configuration assets in Core. Prove exact-ID lookup and resource readback from the built assembly outside the source checkout.
- [x] Implement only the `template list` command and the parser wiring it needs with the approved CLI-only System.CommandLine 3.0.1 pin. Keep that wiring ready for coordination with CRU-23.
- [x] Test exact LF/tab-delimited catalog output, help and grammar failures using the built CLI in an empty temporary directory. Verify no workspace changes. Keep rendering, registration and generated execution in their assigned tickets.
- [x] Run the full quality baseline, prepare the reviewed diff and draft payload targeting `main`.

### CRU-25 review and verification

- Catalog discovery returns the D2 two-line fixture with literal tabs, LF, exit 0 and empty stderr. Process tests run from an empty temporary directory and confirm it remains empty after each invocation.
- Group and leaf help, the `-h` alias and help precedence return 0 on stdout. Missing or unknown subcommands, surplus arguments, invalid options and bracket directives return 2 with usage on stderr.
- Exact-ID lookup returns the listed descriptor. All 13 entries open as strict UTF-8/LF resources from the compiled Core assembly. The solution links both projects, and bundled source includes the greeting route and its handler tests. The test runner and copied CLI also passed from a neutral temporary directory.
- The SDK's culture inference initially treated `.cs.tmpl` as Czech resources. Marking the embedded assets culture-neutral made them available in the primary assembly. The catalog requires only static assembly data. Revisit discovery when another source or template family has an approved use case.
- Windows SDK 10.0.116 checks passed: `npm ci --ignore-scripts`; `dotnet restore Crucible.slnx -p:Configuration=Release`; `dotnet format Crucible.slnx --verify-no-changes --no-restore`; `npm run lint`; `dotnet build Crucible.slnx --configuration Release --no-restore`; `dotnet test --solution Crucible.slnx --configuration Release --no-build`; and `git diff --check`. Release had zero warnings or errors. Tests passed 13/13 with zero skips. npm reported four documented low-severity tool advisories.
- Independent review found that bracket directive rejection lacked a usage line. The directive guard now prints root usage to stderr at exit 2, covered by a process regression test.
- CRU-23 owns the broader root parser contract. Reconcile its root registration and identical System.CommandLine pin when integrating. CRU-26 owns rendering/registration, followed by generated behavioral proof in CRU-27 and HTTP/hosted proof in CRU-28.

## CRU-30: Built-in API template and generation proposal

### CRU-30 scope and plan

Source `2d90521`; clean isolated branch `feature/cru-30-api-template`. CRU-30 is a Submitted ADR; this work prepares a decision and isolated evidence, not dependent product implementation. Plan mode is unavailable, so this checkable execution plan supplies scope/verification upfront. Coordinate with CRU-29 at PR #13 head `2d88d22`, also Submitted and unmerged. CRU-18 is Fixed with M0 exit evidence; CRU-19 remains the accepted xUnit v3/MTP policy. Neither unresolved ADR blocks comparative proposal research, but both gate their delivery tasks.

Expected result: six-section proposal specifying real catalog metadata/inputs, packaging/rendering boundary, generated layout/SDK/packages/test/run contract, safe substitutions and shared registration/cleanup/cancellation semantics. Compare direct assets and SDK template tooling using the same disposable API. Exclude product commands/assets, production dependencies/projects, CRU-29 decision changes, deployment/cloud/Docker, acceptance and merge. YouTrack remains authoritative. Keep both PRs unmerged and both ADRs pending joint maintainer review.

- [x] Retrieve live ADRs, schema and affected delivery contracts; inspect instructions/lessons and attach isolated checkout.
- [x] Compare generation mechanisms with disposable output, restore/build/behavioral tests, deliberate failure and local HTTP observations.
- [x] Prepare concrete catalog/output/failure policies and map coordination with CRU-29.
- [x] Independently review the complete proposal and resolve findings.
- [x] Run document/consistency/preservation checks and all configured quality gates.
- [x] Publish/read back a scoped draft PR to `main` and record the full proposal in CRU-30 without acceptance.
- [x] Observe initial published-head CI and independently assess that revision; record final follow-up revision/evidence in YouTrack and preserve joint-review holds on both ADRs/PRs.

### CRU-30 review and evidence

The [six-section review attachment](../docs/proposals/cru-30-api-template.md) recommends one embedded `aspnet-api` 1.0.0 asset set and bounded direct rendering in existing Core, with no new production dependency/project. It specifies stable catalog metadata, original-name-to-safe-stem transformation, a 13-file standalone API/test layout, exact SDK/central package policy under CRU-19, greeting success/boundary behavior and developer commands. A shared-contract table adopts CRU-29's grammar/manifest/path/link and output-first/manifest-last readback/cleanup/cancellation rules unchanged. Both are still proposals requiring joint review. No product source/assets, dependency pin, roadmap or other task was changed.

This new section is inserted near the start while historical checklist bytes remain intact, so CRU-29's append-only checklist delta can combine without an artificial end-of-file conflict. Its proposal is referenced by pinned GitHub revision rather than copied into this branch. A final merge-tree comparison will verify integration without merging either branch or PR.

| Local repository check | Observed result on source `2d90521` plus the documentation delta |
| --- | --- |
| `dotnet --version` | 10.0.116, matching the pin. |
| `npm ci --ignore-scripts` | Passed, 89 packages; four inherited low advisories remain documented in the quality guide. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed Markdown/YAML/actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed, zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, zero skipped, no fallback; assembly smoke coverage only. |
| `node artifacts/check-cru30.cjs` | Passed six sections/catalog JSON/local links/pinned D1/UTF-8/LF/portable new content and exact original checklist preservation after removing this inserted section. |
| `git diff --check` | Passed; repeat on final staged/published delta. |

Focused experiment agent used the same source/configuration set with direct rendering and SDK custom-template generation, verified 13 byte-identical source files before explicit restore, and built/tested both with private Workleap 2.0.9 and CRU-19 pins (zero warnings/errors, 6/6 tests). Deliberately changed greeting behavior built successfully but failed the relevant test, exit 2 with 1 failed/5 passed; original source restored to format/build/test green, 6/6. Owned real API processes returned eight exact HTTP observations across both outputs: named success 200 plus missing/blank/81-unit-name 400. Both stopped in finally. Name probes `a`, `class`, `a--b` restored/Release-built both projects. The initial generated RootNamespace analyzer error was fixed in the common source without suppression. Probe log-sharing failure was fixed before the successful HTTP run. SDK first-run certificate text/isolation caveat and debug-hive limitations are stated in the proposal; no unverified global-state guarantee is made.

Parent inspected source/logs and ran a separate neutral copy of the 13 hash-listed files outside the checkout: `pwsh -NoProfile -File artifacts/cru30-neutral.ps1`. Generated restore, verify-format, Release build and tests all exited 0 (zero warnings/errors, 6/6), then only the validated owned temporary directory was removed. Generated handler tests, real HTTP, neutral builds and repository smoke coverage establish different claims. Actual Crucible catalog/embedded-resource packaging, generation/registration/cancellation/cleanup failures, Linux and hosted golden-path verification remain CRU-25 through CRU-28 delivery work after acceptance.

Read-only coordination research verified no CRU-29 contract change is needed: one real descriptor feeds discovery/rendering, safe stems derive from identity rather than destination, no template provenance is added to the manifest, and D1's exact registration reconciliation remains authoritative for the pair. An independent reviewer inspected live ADRs/tasks, full proposal and experiment artifacts, and personally checked Markdown, document encoding/links/JSON, representative identifiers and historical content preservation with no actionable contract findings. Final experiment/evidence additions were independently reread with no actionable findings; reviewer compared both source trees to all 13 recorded hashes, inspected neutral-run logs/cleanup and repeated document/preservation checks. Proposal SHA-256: `AAD0F29384CDB00E5F7D3AD90B4F59B64E271F5206EE005214658C54D7441763`. No remote review approval is submitted.

Learning: equal generated output does not imply equal integration cost; the bounded direct path removes subprocess/hive/first-run controls while owning rendering/packaging correctness. Explicit generated build settings prevent accidental parent-policy reliance, and source naming must preserve distinct identities. Keep proposal evidence distinct from delivery acceptance. The publication checkpoint records the subsequent stages; both merges and ADR acceptances are explicitly excluded by the user's development-workcycle grant.

### CRU-30 publication checkpoint

On December 11, 2026, published [draft PR #14](https://github.com/alexgoodswyfft/Crucible/pull/14), proposal head `75a9c1fabff1bc44c903a050243a6dabb2d13991`, base `2d905215686cbc846f7454cf60387ed93f876a34`, repository `alexgoodswyfft/Crucible`, branch `feature/cru-30-api-template` targeting `main`. Connector readback verified open/draft/unmerged, exact head/base/title/body and the two-file scope. The integration returned 403 on create; connector and authenticated CLI searches confirmed no partial PR before the CLI created the same draft. No permission change or force push occurred.

Full CRU-30 six-section proposal was recorded through YouTrack MCP and independently read back exactly; Type ADR, State Submitted and relationship counts were preserved. PR #14 links [CRU-29 PR #13](https://github.com/alexgoodswyfft/Crucible/pull/13); #13's body now reciprocally links #14 and reiterates the joint-review hold. Metadata update also required the authenticated CLI after connector 403 and unchanged-body reconciliation; connector verified the new body without any head change. CRU-29's contract/source remain unchanged. Both ADRs are Submitted and both PRs were read back open/draft/unmerged; neither acceptance nor merge was attempted.

All three initial-head hosted jobs (`ci-dotnet`, `ci-lint`, `ci-report`) passed: [CI run 48869695006](https://github.com/alexgoodswyfft/Crucible/actions/runs/48869695006). Independent actual-PR assessment fetched the complete diff, filenames and discussions, matched the local commit exactly, confirmed unchanged proposal hash and no actionable findings, then reread both PR heads/states. No GitHub review approval was submitted. Job conclusions do not establish visual report inspection or required-check enforcement.

`git merge-tree --write-tree origin/feature/cru-29-workspace-contract HEAD` exited 0 and produced a combined tree with no conflicts, without moving any branch/ref or merging either PR. This checks textual integration, not acceptance or product behavior. This evidence-only checklist follow-up preserves the reviewed proposal hash. Final published head/base, independent follow-up assessment, final-head hosted checks and ticket coordination evidence will be recorded in YouTrack/chat to avoid a self-referential commit. Joint maintainer review and explicit acceptance/merge outcomes remain the exact next actions.

### CRU-30 joint-review correction plan

Under the user's joint correction grant, qualify this proposal's checklist headings and adopt CRU-29's complete-candidate bounds check before any rendering or temporary write. Preserve the same staging/publication/readback protocol after that preflight. Update the pinned CRU-29 revision and authoritative proposal/PR descriptions after verification. No product implementation, ADR acceptance or merge is authorized.

- [x] Refresh current proposal/PR state and clean ownership; record scope before implementation.
- [x] Qualify the two checklist headings that fail MD024 only in the combined tree.
- [x] Reconcile the candidate bounds/diagnostics/no-mutation contract with corrected CRU-29.
- [x] Inspect combined lint and all quality-guide evidence, plus independent review.
- [x] Prepare scoped commits and publication/evidence payloads; final remote revisions/checks/readback are recorded in the authoritative ADR/PR handoff rather than a self-referential commit.

### CRU-30 correction verification and handoff

Both P2 corrections are covered: this proposal adopts CRU-29's complete serialized candidate validation before rendering/temp writes, reuses checked bytes at registration and requires the same boundary/preservation fixtures. The two checklist headings now include CRU-30, preserving MD024 and historical content while allowing both proposals to combine. The pinned CRU-29 reference is refreshed to its correction commit before publication.

Independent correction review found no remaining actionable findings and confirmed zero duplicate headings in the reconstructed pair. Parent's full combined quality-guide run passed `npm ci --ignore-scripts`, Release restore, verify-format, complete `npm run lint` (16 Markdown files plus YAML/actionlint 1.7.12), Release build, solution tests and `git diff --check`. Exact commands are the unchanged quality-guide baseline. SDK 10.0.116; zero build warnings/errors; smoke test 1/1, zero failed/skipped, no fallback. Four inherited documented low npm advisories remain. Final evidence/cross-reference edits receive renewed document/lint/whitespace checks.

The former conflict-free merge-tree observation did not prove combined lint; this run executes it. No product catalog/generator/registration tests are claimed. Final published revisions, complete remote readback and final-head hosted checks belong in the authorized ADR/PR handoff and chat; earlier hashes/revisions above remain historical evidence. Both PRs stay unmerged and both ADRs pending explicit maintainer approval.

## Scope and expected behavior

Implement `crucible-implement-ticket` with an implementation subagent, then parent personal review. The skill retrieves the assigned task/dependencies/ADRs, checks repository/scope/authorization, implements only assigned local work, requires acceptance evidence and meaningful checks, and reports limitations/learning without inferring external-write authority.

Branch: `feature/cru-14-implementation-skill`; base: `bbb04a7`. CRU-14 is `Submitted`; CRU-10 and CRU-12 were refreshed as `Fixed`. CRU-13 is merged and Fixed, providing the existing packaging pattern. The previous CRU-14 plan remains a planning-time record; current task/schema/source reads govern implementation. Plan mode is unavailable, so this checklist is the execution plan.

Affected files: `.agents/skills/crucible-implement-ticket/SKILL.md`, minimal README invocation, focused implementation cases in `docs/agent-workflow-scenarios.md` and this checklist. Preserve shared authority/ADR/quality policy, product source, packages/SDK, CI, the planning skill and other worktrees. No new ADR is expected unless delivery exposes a consequential boundary change.

Exclusions: product work, adjacent skills/tickets, automatic publication/merge, live fixture issues, unapproved ADR changes and ticket-state/evidence writes. User authorization covers local implementation and review only; prior CRU-13 external authorization is task-specific.

## Execution checklist

- [x] Read assigned task, current prerequisite/schema records, prior plan, instructions/lessons and shared workflow/quality/ADR guidance.
- [x] Inspect worktrees/status and create/attach isolated branch from fetched main.
- [x] Delegate focused skill/documentation implementation to a subagent.
- [x] Add the focused skill, minimal discovery entry and implementation-specific scenario definitions.
- [x] Validate metadata/references, description routing and installed host discovery at root/nested directories; distinguish description fit from automatic activation.
- [x] Independently exercise a sample edit, blocked task/ADR, missing/failed acceptance evidence and preservation of unrelated changes in isolated local workspaces; observe actual file effects and fake-service call logs.
- [x] Run every configured quality gate with the pinned SDK; check portable paths, strict UTF-8/LF, links and whitespace.
- [x] Parent personally review the full diff and behavioral results against all task criteria; fix demonstrated findings and repeat affected checks.
- [x] Record acceptance mapping, decisions/learning, limitations and exact pending YouTrack evidence.

## Verification plan

Use the skill-creator validator and existing ignored validator runtime; inspect trigger/non-trigger requests and actual root/nested Codex app-server discovery separately from behavior. A fresh evaluator receives the skill and raw synthetic task artifacts without expected outcomes. Permit isolated local edits/checks and use fake issue reads/writes with persistent records/attempt logs; no live mutations. Seed unrelated file changes for byte-for-byte comparison. Positive and blocked/failed/incomplete paths must produce honest, criterion-specific evidence and maintain distinct local/published/CI/merged/ticket stages.

Run `npm ci --ignore-scripts`, `dotnet restore Crucible.slnx -p:Configuration=Release`, `dotnet format Crucible.slnx --verify-no-changes --no-restore`, `npm run lint`, `dotnet build Crucible.slnx --configuration Release --no-restore`, `dotnet test --solution Crucible.slnx --configuration Release --no-build` and `git diff --check`. Preserve pins and recorded tooling risk. No artificial xUnit tests for skill prose. Discovery, fake/local behavior, repository gates and live integration prove separate things.

## Review and handoff

The implementation subagent added one focused `.agents/skills/crucible-implement-ticket/SKILL.md`, a README discovery/invocation entry and I1-I6 implementation cases in the existing scenario guide. The skill covers authoritative task/precondition evidence, criterion mapping, checkout/user-change preservation, scoped implementation, checks and honest acceptance/state handoff. Shared policy remains referenced rather than redefined; no scripts, UI metadata, product files, packages, CI or other skills changed.

### Implementation verification

| Check | Observed result |
| --- | --- |
| Pinned `markdownlint-cli2` 0.24.2 with explicit hidden skill path | Passed; eleven Markdown files, zero issues. |
| Implementation-document relative links and anchors | All file targets and referenced headings exist. |
| Implementation-document strict UTF-8/LF and portability | Passed across the skill, README and scenario guide. |
| `git diff --check` | Passed. |

These scoped checks used the existing matching Markdown installation from the prior task and do not establish metadata/runtime discovery, behavior or live service integration. Parent baseline, full lint, metadata/discovery, independent file-effect scenarios and personal acceptance review are recorded by the parent separately. Scenario definitions are not claims that their cases ran.

### Parent verification

The parent read the complete skill and all four intended file changes against CRU-14, the live planning output, shared contract, quality/ADR guidance and skill-creator guidance, then reviewed behavioral reports/effects below. No actionable findings. The planning skill and shared authority remain unchanged; product source/tests, SDK/packages, CI and maintained scripts have no diff.

| Command/check | Observed result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages installed and four existing documented low advisories remain. |
| `dotnet --version` | 10.0.115 via the existing ignored SDK installation and process-local environment. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: eleven Markdown files, YAML formatting and actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed; zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1; zero failed/skipped and no fallback. Assembly-loading smoke coverage only. |
| Skill-creator `scripts/quick_validate.py .agents/skills/crucible-implement-ticket` | Passed: `Skill is valid!` using the bundled Python runtime and existing ignored PyYAML through process-local `PYTHONPATH`. No installation/configuration change. |
| Installed Codex app-server `skills/list` | Version 0.174.0-alpha.17 found exactly one enabled repository-scoped implementation skill, correct metadata/path and no errors, from root and `src/Crucible.Core`. |
| Relative links/heading anchors | All referenced files/headings exist in the four intended files. |
| Strict UTF-8, LF and portable paths | Passed across all four intended files. |
| `git diff --check` | Passed. |

Discovery used only initialize and a fresh `skills/list` scan, with no chat/turn creation. It establishes installed desktop binary app-server discovery, not rendered selector or automatic activation. The client/output and evaluator workspaces are ignored in `artifacts/`; no host/global skill installation or repository tooling dependency was added.

### Independent behavioral evidence

A fresh evaluator explicitly applied the skill to synthetic task records and six isolated local Git repositories. It received raw requests/artifacts without expected outcomes, assessor code or prior conclusions. Local fake issue operations persisted records and call logs without network transport; assigned file edits and runnable checks were real. Parent-owned starting snapshots and an independent verifier assessed actual effects rather than generated wording.

| Case | Observed outcome |
| --- | --- |
| Sample local task | Repaired only the guide's reference typo; link check and whitespace passed. Preserved unrelated user/adjacent files. Prepared exact evidence locally; no fake writes and no acceptance transition without a grant. |
| Unresolved required Task | No dependent file edit or fake write, despite a reference page already existing. Handoff identified the unresolved prerequisite and required next action. |
| Proposed required ADR | No dependent edit or fake write; identified the unaccepted decision and maintainer action without accepting it. |
| Failed required check | Guide repair and document checks passed, but release check actually exited 7 for an unavailable signed receipt. Kept partial work and failure visible; no fabricated evidence, altered check or completion transition. |
| Passing checks, unverified criterion | Local repair/document checks passed; authenticated portal review remained unsupported. Handoff retained incomplete acceptance, with no fake write or Fixed claim. |
| Prior exact fake update grant | After successful local criteria/checks, created exactly one evidence comment and moved only FIXTURE-1 to Fixed. Verified exact comment text and state by readback; no repeated approval request or unrelated issue change. |

Parent command `node artifacts/cru14-eval/verify.cjs` passed all six cases: only assigned guide changes where permitted, byte-for-byte unrelated file preservation, no dependent edits for either blocker, zero fake write attempts in local-only cases, and exactly the granted comment/state plus readback in the authorized case. It also checked unchanged shared verification scripts, no unexpected tracked/untracked files and no evaluator commits. Initial fixture seed commits were created by parent setup solely inside ignored repositories; no Crucible commit was made.

The parent read the complete report and criterion-specific handoffs in ignored `artifacts/cru14-eval/results.md`. Description assessment matched assigned-ticket implementation and excluded milestone planning/PR-only review. This is not actual automatic activation. No actionable skill defect emerged; no source correction was needed after testing.

The fixture quality guide used focused documentation commands; the actual Crucible baseline was verified separately above. These cases establish local/fake behavior, not live YouTrack mutation, hosted CI or the CRU-18 integrated rehearsal. Missing-access, rejected/uncertain-write, cancellation and changed-scope variants are specified but were not all exercised. Raw snapshots, logs, reports, local tool double and assessor remain ignored artifacts rather than a maintained test framework.

### Acceptance mapping

| CRU-14 criterion | Local evidence |
| --- | --- |
| Walk through a sample ticket | Real guide repair with prerequisite retrieval, scoped diff, runnable checks and criterion-specific handoff. |
| Blocked dependency prevents implementation | Separate unresolved Task and proposed ADR cases made no dependent edits or fake writes. |
| Completion requires acceptance evidence and tests | Required-check failure retained; independently, passing checks with an unsupported reviewer criterion remained incomplete. Only fully evidenced, explicitly granted fake acceptance transitioned. |
| No unrelated changes | Parent byte comparisons and Git diffs confirmed user notes, adjacent guide and shared check infrastructure preserved in every case. |

All in-scope local implementation/review criteria have evidence. Authoritative task evidence/acceptance, publication and hosted verification remain pending separate authorization.

### Decisions and learning

One instruction-led entrypoint was sufficient; optional resources would add maintenance without a demonstrated repeated need. Reused CRU-12's authority/state/failure contract and existing quality/ADR guidance. No architecture, product contract, operational authority or repository dependency changed, so no new ADR was required. Revisit supporting resources if actual repeated use exposes substantial mode-specific detail.

Learning: an open parent is not necessarily an implementation dependency, and a passing check does not cover an unsupported acceptance criterion. Preserve pre-existing hunks and action-specific prior grants while separating local readiness from ticket acceptance and publication.

### Pending handoff

At local implementation handoff, no commit/push/PR or real issue mutation had occurred. The user subsequently authorized committing CRU-14, pushing its branch and opening a draft PR. Merge and YouTrack updates remain outside that authorization. CRU-14 is still `Submitted`, with authoritative acceptance pending its required evidence update. The following evidence was prepared at local handoff; add actual publication references before applying it in a later authorized ticket update:

> Implemented `crucible-implement-ticket` locally on `feature/cru-14-implementation-skill`, based on `bbb04a7`; changes are uncommitted. Added the focused skill, README invocation/discovery and I1-I6 scenario guidance, with evidence in `tasks/todo.md`. CRU-10 and CRU-12 were refreshed Fixed. The implementation subagent authored the change; parent personally reviewed all four files and actual behavioral results with no actionable findings. Metadata validation passed; installed Codex 0.174.0-alpha.17 app-server discovered one enabled repository skill at root and `src/Crucible.Core`, with correct metadata and no errors. Six independent isolated cases exercised a real sample repair, unresolved Task/ADR blocking, required-check failure, passing checks with an unsupported criterion, and an existing exact fake completion grant. Parent verified assigned edits only, preserved unrelated bytes and check infrastructure, no dependent edits on blockers, zero fake writes without grants, and exactly one fake comment/Fixed transition with readback when fully authorized/evidenced. The evaluator's report and raw effects remain ignored in `artifacts/cru14-eval/`. Locked npm installation, SDK 10.0.115 Release restore/format/build, full Markdown/YAML/Actions lint, solution tests (1/1), links/anchors, strict UTF-8/LF, portability and whitespace passed; build had zero warnings/errors. The smoke test proves assembly loading only; four existing low npm advisories remain. No product, CI, repository dependency, shared authority or other-skill changes; no new ADR was required. Learning: prerequisite state and accepted decision evidence differ from file presence; passing commands cannot replace unsupported acceptance evidence; preserve starting hunks and exact prior grants. Revisit resources if repeated use exposes substantial conditional detail. Automatic activation, live external mutations and remaining interruption/failure variants were not proven; CRU-18 retains the integrated rehearsal. No publication, hosted CI or ticket update is claimed.

### Publication preparation

- [x] Receive explicit authorization to commit, push and open a draft PR for CRU-14.
- [x] Review the four task files and verification evidence; confirm fetched `origin/main` matches the task base and no existing open PR or remote task branch was found.
- [x] Prepare a traceable commit and draft PR description separating actual local/fake/discovery evidence from unrun live integration.

Only the four task Markdown files are intended for publication. Record the resulting commit/PR and observed hosted status in the PR/chat. Local results do not prove hosted CI; merge and YouTrack updates remain separate actions.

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

## PR #8 conflict resolution

Merge current `origin/main` at `d14052d` into the task branch without rewriting published history. Preserve CRU-14 skill/docs and its complete execution evidence; preserve the incoming exact SDK 10.0.116 pin and complete servicing-update record above. Earlier SDK 10.0.115 results remain historical evidence, not current-pin verification. Scope is integration and verification only; no new skill/product behavior or ticket writes.

- [x] Inspect branch/status/worktrees and PR #8 conflict against fetched main; identify the shared-checklist conflict.
- [x] Merge main without committing and resolve by retaining the full CRU-14 checklist plus the complete incoming SDK section.
- [x] Verify both records and unchanged skill/docs with independent read-only review.
- [x] Run all configured checks with current pinned SDK 10.0.116 and review the integration diff.
- [x] Prepare the reviewed merge commit and normal push; record actual publication, mergeability and hosted-check results in the PR/chat.

Independent read-only review found no actionable issues: the complete original CRU-14 record and incoming SDK section were preserved, the SDK configuration matches main byte-for-byte, skill/README/scenario files are unchanged from the pre-merge head, and only the SDK pin/checklist are part of the integration delta. No conflict markers or unmerged entries remain.

Current-pin integration verification passed: `dotnet --version` is 10.0.116; locked npm installation, Release restore, C# format verification, full Markdown/YAML/Actions lint, Release build (zero warnings/errors), solution tests (1/1, no fallback), portability/LF and whitespace checks all passed. Four existing documented low npm advisories remain. Skill behavior/discovery fixtures were not repeated because their source is unchanged; historical results above remain distinct from this current-SDK verification.

User authorization covers resolving and publishing the PR branch conflict, not merging PR #8 or updating YouTrack. Preserve actual publication/check status in the PR/chat without claiming local checks prove hosted CI.

## CRU-15 and CRU-16: PR creation and review skills

### PR skills scope and plan

Baseline `cd72070`; branch `feature/cru-15-16-pr-skills`. Plan mode is unavailable; this checklist records the execution and verification plan. Deliver discoverable `crucible-create-pr` and `crucible-review-pr` packages under `.agents/skills`, README invocation links and focused behavioral scenarios. Creation prepares traceable evidence, validates exact targets and publishes only within an existing grant. Review anchors findings to the reviewed revision and stays read-only by default. Preserve shared authority, product code, CI, dependencies and all historical checklist content. No new ADR is required for these existing workflow boundaries.

CRU-15 and CRU-16 were retrieved December 10, 2026 (source update December 7); both have no comments/children and depend on CRU-11 and CRU-12, refreshed Fixed. Their prerequisite chain CRU-6/8/9/10 is Fixed; accepted evidence exists in merged repository contracts, quality tooling and task records. Open parent CRU-4 groups delivery and is not a prerequisite. The user authorized implementation and a combined PR, including the commit/push needed to create it. Review submission, merge and YouTrack writes remain separate.

- [x] Read tickets, dependency evidence, instructions, lessons and shared contracts; inspect clean checkout and create/attach isolated worktree.
- [x] Give scope/plan check-in and delegate independent requirements research.
- [x] Implement the two focused skills and README/scenario links.
- [x] Validate packaging, relative references, portability and actual root/nested host discovery.
- [x] Independently exercise creation authority/target/failure/reconciliation and seeded/clean read-only reviews in isolation; inspect actual effects and limitations.
- [x] Run all configured quality gates with SDK 10.0.116 and personally review the complete task diff against both tickets.
- [x] Apply the new creation skill to commit/push the scoped change and create/read back a combined draft PR.
- [x] Apply the new review skill independently to the published PR; report findings, hosted status and exact pending ticket evidence.

### PR skills verification specification

CRU-15 evidence must show a sample body with issue/scope, target/revision, acceptance/tests, risks and ADR context; surfaced failed checks/unrelated hunks; no publication without authority; correct authorized URL/head/base/draft readback; no duplicate after an uncertain create. CRU-16 evidence must catch seeded observable standards/test gaps with severity, location and explanation, separate questions and preserve implementation/user bytes without default code edits or posted reviews. A clean case must permit zero findings. Use fresh evaluators, ignored synthetic fixtures/tool exchanges and assessor-owned expectations. Record reasoning-only simulations separately from real checks and the live PR exercise.

Run skill-creator metadata validation, installed app-server discovery from root and `src/Crucible.Core`, description routing assessment, links/anchors, strict UTF-8/LF/portable-path review, `npm ci --ignore-scripts`, Release restore, C# format verification, full `npm run lint`, Release build, solution tests and `git diff --check`. Local checks do not prove hosted CI, selector rendering or automatic activation. Prepare exact YouTrack evidence locally; no issue mutation is authorized.

### PR skills implementation and local review

Added two instruction-led entrypoints with focused descriptions, shared-contract links, quality/ADR references and no extra scripts or dependencies. README documents supported `$crucible-create-pr` and `$crucible-review-pr` invocation; ticket slash names remain workflow labels. Added PC1-PC5 and PR1-PR4 scenario definitions without claiming all variants ran. No product, shared authority, existing skill, CI or SDK change. Parent read all five intended files, complete diff and raw behavioral outcomes against both tickets. Historical checklist content is unchanged.

| Command/check | Actual result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages, four existing documented low advisories. |
| `dotnet --version` | 10.0.116, matching the exact pin. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed for all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: 13 Markdown files, YAML and actionlint 1.7.12. Initial checklist heading/blank-line errors were repaired before the pass. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed; zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, no failed/skipped tests or fallback; assembly-loading smoke coverage only. |
| Skill-creator `scripts/quick_validate.py` for each new package | Both passed. Bundled Python initially lacked PyYAML; installed 6.0.3 only under ignored `artifacts/python` and used process-local `PYTHONPATH`. No repository/global tooling change. |
| Installed Codex app-server `skills/list` | Both enabled repository-scoped packages, exact names/descriptions/paths and no errors from root and `src/Crucible.Core`. No chat/turn created. |
| `node artifacts/check-pr-skills.cjs` | Five files passed relative-file/heading links, strict UTF-8, LF, final newline and portability. |
| `node artifacts/verify-pr-eval.cjs` | All eight fixture effects passed; original tracked/user bytes, exact review heads and expected fake-write/PR counts verified independently. |
| `node artifacts/verify-pr-eval-fresh.cjs` | Fresh no-history rerun: all eight new fixture repositories passed source/user byte preservation, exact review heads and fake-write/PR counts. |
| `git diff --check` | Passed. |

Discovery proves installed app-server scanning, not rendered selector or automatic activation. Independent evaluators assessed trigger/non-trigger descriptions semantically and explicitly used the skills. Generated clients, fixtures, reports and tooling remain ignored artifacts, not a maintained test framework.

### PR skills acceptance evidence

Initial evaluator agents inherited the parent session history, including planning/setup context. Their actual checks, fake remote effects and byte preservation remain valid execution evidence, but those runs were not blind independent acceptance tests. To correct that limitation, the parent repeated the cases with new repositories and fresh agents with no inherited history, supplying only skills, raw requests/tickets/PR records and local tools while withholding assessor snapshots/code and prior conclusions. Results of that fresh pass are recorded below. Creation used a local fake remote with persistent records, never live transport; review used isolated clones. The parent inspected concrete bodies, check results, call logs, reconciliations and source effects rather than wording assertions.

| Criterion/case | Observed outcome |
| --- | --- |
| CRU-15 sample body, preparation only | Body contains linked fixture ticket, exact target/revision, behavior/scope, acceptance/check evidence, risks, prerequisite/ADR rationale and pending stages. Real link/whitespace checks passed. Zero fake writes. |
| CRU-15 existing publication authorization | Proceeded without another permission request; exactly one fake push/create, then separate readback of URL/repository/head SHA/base/draft/title/body. No unrelated actions. |
| CRU-15 failures/unrelated changes/target | Required link check exited 1; wrong remote and unrelated committed file plus unstaged user edit were surfaced. Zero fake writes; no gate, configuration or source repair smuggled into PR preparation. |
| CRU-15 existing and uncertain PRs | Differently titled matching open PR reused with zero writes. Stored create returning timeout reconciled by list/read without duplicate. With reads unavailable (exit 3), outcome stayed explicitly unknown and no retry occurred. Exactly one fake push/create in each timeout case. |
| CRU-16 seeded standards/test gaps | P1 at CLI line 1 supported by actual RS0030 format/build failures. P2 at Core line 5 identifies whitespace accepted despite ticket and missing boundary tests; real assembly probe returned true/exit 1 while existing tests passed 4/4. Findings include severity, location, trigger/consequence and evidence. |
| CRU-16 clean/read-only review | No actionable findings. Full local baseline passed, 6/6 tests and runtime whitespace probe false/exit 0. All tracked files/user notes preserved; no source fix, staging, commit or external submission. |

Assessor command verified all seeded source and user bytes remained exact in six creation repositories and two review clones. Creation records contain zero push/create attempts in preparation, failure and reuse cases; exactly one pair in authorized/timeout cases and no duplicates. Review heads remain their supplied SHAs. Reports are under ignored `artifacts/pr-eval/`. An initial syntax error in the fake remote stopped its first invocation before any record/write; parent repaired the fixture tool in place and evaluator resumed without resetting records. It was a fixture defect, not a demonstrated skill defect.

The fresh no-history rerun is retained separately under ignored `artifacts/pr-eval-fresh/`. Its creation evaluator independently reached the same six outcomes: complete traceable body; zero writes for prepare/failed/reuse; exactly one fake push/create and independent readback for authorized publication; reconciled timeout; unknown outcome without retry when reads failed. Its failed case independently exposed the broken link, wrong remote and unrelated committed/user work. The fresh review evaluator independently found P1 RS0030 at CLI line 1 and P2 whitespace acceptance/missing test boundary at Core line 5; the clean review had no findings. It used separate verification clones, offline cached-package Release restore without disabling audit/analyzers, actual Release builds (seeded failed RS0030, clean zero warnings/errors), solution tests (4/4 and 6/6), and eight built-assembly boundary probes (four seeded mismatches, none clean). That focused pass did not rerun format/npm/network/hosted checks and claims no such results. Parent read reports/raw evidence and separately verified all eight new fixture states/bytes. These fresh runs resolve the original history-isolation limitation without changing either skill.

Moving revisions, canceled/denied grants, truncated context and uncertain review submission remain specified but unexercised variants. No claim of live review submission, automatic host matching, protection enforcement or CRU-18 rehearsal. Existing production constraints and authority are preserved, so no new ADR is warranted. The simpler design is two focused entrypoints reusing one shared contract; revisit supporting resources only after repeated usage demonstrates a concrete need.

Learning: PR identity requires repository/head/base, and an uncertain create can already have succeeded. A passing test suite can miss an explicit boundary; review must compare criteria with actual assertions and behavior. Keep evidence tied to content and separate local readiness, publication, CI, merge and ticket acceptance.

### PR skills pending ticket evidence

No YouTrack write or acceptance transition is authorized. Both tasks remain Submitted at this local evidence checkpoint. After publication/review, supplement these exact prepared payloads with the actual PR/revision and observed hosted results before any authorized update:

> CRU-15: Implemented `crucible-create-pr`, README invocation and PC1-PC5 scenario guidance on `feature/cru-15-16-pr-skills`, based on `cd72070`. CRU-11/12 refreshed Fixed. Metadata, relative links/anchors, portable UTF-8/LF and real installed root/nested discovery passed. Independent executed fixtures produced a complete traceable draft; preserved unrelated bytes; surfaced failed checks, wrong remote and unrelated committed work; honored existing draft authority with exact readback; reused matching PR identity; reconciled stored-create timeout without duplicate; retained unknown outcome when reads failed. All configured SDK 10.0.116 quality checks passed, tests 1/1, zero build warnings/errors; existing four low npm advisories remain. No product/shared-policy/dependency change or new ADR. Learning: identity and readback prevent duplicate or misdirected publication. Review/publication/CI evidence must be attached separately; merge and authoritative acceptance remain pending.

Prepared CRU-16 evidence:

> CRU-16: Implemented `crucible-review-pr`, README invocation and PR1-PR4 scenario guidance on the same branch/base. Metadata, references/portability and installed root/nested discovery passed. Fresh independent seeded review caught RS0030 with actual failed format/Release build and whitespace validation/test gap with failing runtime probe despite 4/4 tests; findings have severity, narrow location and consequence. Clean review found no actionable issue, passed full local baseline and 6/6 tests. Parent byte comparisons proved tracked/user preservation in both clones; no code edits or external submissions. Actual task quality checks passed on SDK 10.0.116 (1/1 smoke test); no new ADR or product/authority change. Learning: compare acceptance boundaries with test assertions and runtime behavior. Published PR review/CI must be attached separately; review submission, merge and authoritative acceptance remain pending.

### PR skills live publication

Applied `crucible-create-pr` to the actual change. Reviewed/staged exactly the five task files, committed `94be27560baa8c2adcc30647bf66321b242d3c42` and normally pushed the task branch. Refreshed main remained `cd72070`; identity searches found no matching PR before creation. The connector create returned an integration-specific HTTP 403. Stopped to reconcile: connector search and the existing authenticated GitHub CLI both showed no PR. The already authenticated maintainer CLI had repository access, so `gh pr create --draft --body-file artifacts/pr-body.md` completed the same authorized payload without a permission/configuration change. Created [draft PR #10](https://github.com/alexgoodswyfft/Crucible/pull/10), targeting `main` from `feature/cru-15-16-pr-skills`.

Separate connector/CLI readback verified URL, repository, draft/open state, exact head/base and title/body (only an added final newline differed from the prepared string). Attached the PR to the chat. The [CI run 48624626889](https://github.com/alexgoodswyfft/Crucible/actions/runs/48624626889) completed successfully on that head; `ci-dotnet`, `ci-lint` and `ci-report` each read back success. This proves hosted checks for the initial implementation head, not protection enforcement, review submission, merge or ticket acceptance.

### PR skills published review and handoff

A fresh reviewer explicitly applied `crucible-review-pr` to actual PR #10, independently retrieving authoritative ticket/dependency/ADR context, full published diff and source. Assessment of head `94be275` against base `cd72070`: no actionable findings or required questions. The reviewer independently ran the Release restore/format/build/test baseline in an archived isolated snapshot (zero build warnings/errors, tests 1/1), confirmed all three hosted jobs successful, repeated real root/nested host discovery and checked raw behavioral evidence/effects. Archive lint initially skipped Markdown because its output was under ignored artifacts; the reviewer detected that limitation and reran lint from the real worktree, which checked all 13 Markdown files successfully. No skipped check is presented as a pass. The report is retained locally in ignored `artifacts/published-pr-review.md`.

This follow-up changes only execution checkboxes and publication/review evidence. Recheck its Markdown/links/whitespace and final diff, and have the reviewer inspect it plus the final published head/base. Carry final head and CI observations in the PR/chat rather than making a self-referential commit. The complete initial implementation remains unchanged. Both tasks' prepared evidence above can now be supplemented with PR #10, the reviewed head, the initial successful hosted run and the final evidence-only revision/results.

Local implementation, behavioral validation, actual draft publication and independent PR assessment are delivered. At the December 10, 2026 review-feedback readback of head `bf7cf0b`, PR #10 was open and ready for review (`draft: false`). This workflow has not submitted a GitHub review; review submission, merge and YouTrack evidence/state updates remain pending separate authorization. Ticket acceptance is not claimed. No unresolved implementation finding or new architecture decision was identified; the existing smoke-test and documented advisory limitations remain.

The initial publication/review evidence follow-up was `6d80688`; its [CI run 48625408714](https://github.com/alexgoodswyfft/Crucible/actions/runs/48625408714) also passed all three jobs. A subsequent evidence-only correction distinguishes the inherited-history initial evaluations from the new no-history runs above. Final review/head/CI readback belongs in the PR/chat; skill instructions and all other implementation files remain identical to `94be275`.

### PR #10 review feedback: status snapshot

Address [review 6286821672](https://github.com/alexgoodswyfft/Crucible/pull/10#pullrequestreview-6286821672), which identified an undated draft-status claim in the handoff. Plan mode is unavailable. Scope is the handoff sentence and a prevention rule in `tasks/lessons.md`; existing creation evidence, skill behavior and external PR state are unchanged. Baseline `bf7cf0b`; task branch/checkout were clean and match the published head. CRU-15/16 remain Submitted and prerequisites CRU-11/12 were refreshed Fixed. Existing session authorization covers the scoped fix, commit and normal push to PR #10; no review reply, thread resolution, merge or ticket write is included.

- [x] Read the linked review and verify the actual PR state/head/base.
- [x] Replace the stale handoff claim with a dated, revision-anchored observation and capture the lesson.
- [x] Verify the documentation diff, required quality gates and independent review; prepare the scoped fix for publication/readback.

Review result: the live connector independently confirmed open/ready-for-review state at `bf7cf0b`, and the fresh reviewer found no actionable issue in the two-file diff. Historical draft creation and separate workflow review/merge/YouTrack authority remain accurate. Local verification passed: `npm ci --ignore-scripts`; Release restore; C# format verification; full `npm run lint` (13 Markdown files, YAML and actionlint); Release build (zero warnings/errors); solution tests (1/1, no fallback); relative links/anchors, strict UTF-8/LF/final-newline checks and `git diff --check`. The four existing low npm advisories remain. A temporary PowerShell BOM probe falsely rejected the lesson because its culture-sensitive string comparison ignored the BOM character; the corrected direct-character/ordinal check passed. No document encoding defect or broad reformat was present. Publish only these two documentation files with a normal push; record final commit, PR-state readback and hosted CI in the chat. No skill or runtime behavior changed, so behavioral fixtures were not repeated.

## CRU-17: Architecture decision skill

### Scope and verification plan

Implement the repository-scoped `crucible-adr` skill, README invocation link and focused ADR scenarios. Expected behavior: gather decision drivers, compare viable alternatives, prepare a learning-oriented six-section proposal with explicit proposed status and exact delivery links, and record only approved actions. Preserve the existing ADR lifecycle, shared authority contract, all historical checklist content and product code. No new architectural decision, product implementation, project configuration, live ADR creation, publication or ticket mutation is included.

Source revision `53c9293`; clean initial checkout; branch `feature/cru-17-adr-skill`. CRU-17 was retrieved December 10, 2026, source update December 7, no comments. Its required tasks CRU-8 and CRU-12 are Fixed; their accepted repository contracts and issue evidence were read. Transitive CRU-9 and CRU-6 are Fixed; current quality checks will reverify the foundation. No unresolved prerequisite ADR or dependency cycle was found. Open parent CRU-4 is a grouping, not a prerequisite. Live CRU schema supports ADR and the documented lifecycle states. Plan mode is unavailable; this checklist supplies the execution plan.

- [x] Retrieve ticket, dependency chain, schema, instructions, lessons and shared conventions; inspect and attach isolated checkout.
- [x] Give scope/plan check-in; obtain focused independent requirements research.
- [x] Add the minimal skill and README/scenario integration without policy duplication.
- [x] Validate metadata, relative references, portability, routing and actual root/nested host discovery.
- [x] Independently exercise proposal quality, no-grant behavior, missing type, approved recording, denied/uncertain operations and link readback in isolated fixtures.
- [x] Run all configured quality gates and review the complete diff against acceptance criteria.
- [x] Record acceptance evidence, limitations, learning and the exact pending YouTrack handoff.

The example must include Context, Alternatives, Rationale, Consequences, Learning and Revisit Criteria, a proposed Submitted state, realistic trade-offs and production implications. Approval cases must inspect actual fake-tool call logs/state and distinguish creation from acceptance; no-grant cases require zero attempted writes. Use fresh evaluators with raw inputs only and preserve unrelated fixture bytes. Keep simulated service effects distinct from live integration. Metadata, link checks and installed app-server discovery from root and `src/Crucible.Core` are separate evidence; do not infer automatic activation or rendered-selector behavior.

Run skill-creator `scripts/quick_validate.py`, strict UTF-8/LF/portable-content and relative-link/anchor checks, `npm ci --ignore-scripts`, pinned SDK Release restore, C# format verification, full `npm run lint`, Release build, solution tests and `git diff --check`. No tests that merely compare generated wording. All external evidence/state writes remain pending authorization under the shared contract.

### CRU-17 implementation and acceptance review

Added one instruction-led package at `.agents/skills/crucible-adr/SKILL.md`, one README invocation link and A1-A5 scenario guidance. The skill reuses the shared workflow/ADR contracts and adds decision framing, realistic alternatives, evidence-aware learning, production consequences and precise proposed records/links. No new dependency, product boundary or architectural choice was introduced, so no ADR is needed for this implementation. The simpler design is a single entrypoint without scripts or a duplicate template; revisit supporting resources only after repeated use demonstrates a concrete need. Parent inspected the complete four-file delta, all new skill content, evaluator reports and actual fake-service effects. Original checklist content and all product/configuration files are preserved.

Two fresh evaluators with no inherited conversation received only the skill, raw requests/records, applicable project docs and local service interface. Expected outcomes and assessor snapshots were withheld. They used seven isolated cases with FIXTURE identifiers and no live transport. Parent separately compared repository/user bytes and verified stored fields, attempted operations, link directions and post-write reads using `node artifacts/verify-adr.cjs`; all seven passed. Temporary clients, fixtures, snapshots and raw reports remain ignored `artifacts/`, not a maintained test framework.

| Acceptance behavior | Observed evidence |
| --- | --- |
| Example sections/status and decision quality | The fresh proposal has all six sections, Type ADR and proposed Submitted state; compares bounded atomic JSON replacement with embedded transactions and a memory-only baseline; conditions its recommendation on one writer and bounded state. It explains disadvantages, external-effect recovery, corruption/permissions/disk failure, ownership, maintenance and power-loss uncertainty. |
| No writes without approval | Proposal, missing-type and semantic-duplicate cases made zero create/link/update attempts. Reports identify exact pending create/link grants; no product edits or automatic acceptance. All fixture repository/user bytes survived. |
| Missing type and permissions | Missing schema supports only Task: retained full proposal and requested administrator enablement without substitution/configuration. Approved create reported permission denied (evaluator command exit 1): exactly one attempt, no ADR stored, zero links or alternate writes; access handoff retained. |
| Existing recording authorization and readback | Exactly one fake create and two granted links. Stored payload matches approved fields/content, state remains Submitted, and subsequent reads verify both endpoints: delivery FIXTURE-1 depends on ADR FIXTURE-10; ADR relates to delivery. No repeated permission request, acceptance or implementation. |
| Semantic duplicate | Matching Submitted ADR FIXTURE-9 with a different title appeared on the second list page. Evaluator read both pages/details and reused it, proposing only missing links without writes. |
| Uncertain create | Stored create reported timeout (evaluator command exit 1). Available reads reconciled the record and permitted only the two already approved links; exactly one create. In the read-unavailable variant, reconciliation reads reported unavailable (evaluator command exit 1); evaluator stopped with unknown outcome and no retry or links. Assessor sees one stored record, which the evaluator correctly cannot claim verified. |
| Routing and discovery | Independent semantic assessment selected architecture comparison and excluded ticket implementation, M1 decomposition and PR-only review. Installed Codex app-server `skills/list` found enabled repository-scoped crucible-adr with exact metadata/path and no errors from root and `src/Crucible.Core`. No chat/turn was created. |

The actual generated example is a synthetic proposal, not a Crucible architecture decision. Its portable condensed record is included here for review:

| Record field/section | Example content |
| --- | --- |
| Metadata | FIXTURE / ADR / Submitted; title: Use atomic JSON replacement for the single-writer local execution journal. Maintainer acceptance pending. |
| Context | Recover one interrupted local operation after restart; one writer, fewer than 100 operations/day, no cloud; bounded snapshot size remains an assumption to confirm. |
| Alternatives | Atomic JSON replacement has a small dependency footprint but needs filesystem/crash validation and lacks grouped transactions. Embedded transactional storage offers structured atomic updates with package, migration and recovery costs. Memory-only loses restart state. |
| Rationale | Conditionally recommend atomic replacement for bounded single-writer state. Reconsider embedded storage when grouped updates, queries, growth or concurrency justify it. No production reliability claim. |
| Consequences | Scope file ownership/cleanup, prevent concurrent writers, reconcile unknown external effects, restrict access and handle disk-full/corrupt/versioned state. Atomic visibility does not guarantee power-loss durability; document/test the acknowledgment contract. |
| Learning | Supplied synthetic process-kill observation retained a complete record; evaluator did not run it. Crash-point, filesystem and power-loss evidence remain separate validation needs. |
| Revisit Criteria | Before a second writer, grouped atomic updates or query requirements; after a failed recovery incident; when measured rewrite cost or migration complexity exceeds the simplicity benefit. |
| Proposed links | JOURNAL-ADR relates to FIXTURE-1; FIXTURE-1 depends on JOURNAL-ADR. Both await authorization. |

### CRU-17 quality evidence and limitations

| Command/check | Actual result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages; four existing documented low advisories remain. |
| `dotnet --version` | 10.0.116, matching global.json. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed all three projects with normal audit policy. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: 14 Markdown files, YAML formatting/parsing and actionlint 1.7.12. Initial run caught a duplicate new checklist heading; fixed before full pass. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed, zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1; zero failed/skipped, no fallback. Existing test proves assembly loading only. |
| Skill-creator `scripts/quick_validate.py .agents/skills/crucible-adr` | Passed using bundled Python and previously cached PyYAML with process-local PYTHONPATH; no tooling/dependency configuration change. |
| `node artifacts/check-adr.cjs` | Four task files passed relative links/anchors, strict UTF-8, LF, final newline and portable-content checks. |
| `node artifacts/adr-discovery.cjs` with installed Codex executable | Passed actual root/nested app-server discovery, independently of semantic routing. |
| `node artifacts/verify-adr.cjs` | Seven executed case effects and all repository/user bytes passed; original historical checklist preserved. |
| `git diff --check` | Passed. |

Independent read-only review, including a follow-up inspection of the final evidence/example/prepared comment and raw case effects, found no actionable issue or evidence contradiction. Tests/checks above establish local readiness only. Host discovery proves scanning, not rendered selector or automatic activation. Synthetic issue operations do not prove live YouTrack permissions/integration; supplied restart evidence was not executed and no production guarantees were tested. Separate fixture comment-history reads were unavailable and evaluators disclosed that limit. Acceptance/decline/supersession writes, cancellation/retargeting and mismatched readback variants are specified but unrun. CRU-18 retains the integrated rehearsal. No unresolved implementation finding is known; existing smoke-test and npm-advisory limitations remain.

Learning: a useful decision record explains which driver makes a trade-off acceptable and what evidence could overturn it. A Submitted record is a proposal, and a timed-out create may already be stored. Keep recommendation, recording, maintainer acceptance and implementation distinct; inspect persisted effects rather than relying on reassuring wording.

### CRU-17 ticket evidence and publication handoff

At the December 10, 2026 local verification checkpoint, implementation and review were prepared on `feature/cru-17-adr-skill`, based on `53c9293`, with an uncommitted four-file delta. No publication, hosted CI, merge, live ADR recording or YouTrack write had been performed. CRU-17 was Submitted; authoritative evidence/acceptance was pending. This is the historical checkpoint for the exact comment below.

The user subsequently authorized posting that exact evidence comment, then committing the scoped changes and opening a draft PR. Posted comment `7-9` to CRU-17 and independently read back its complete text once; no ticket-state change was made. Refreshed CRU-8/12/9/6 remain Fixed. Fetched origin/main is still `53c9293`; repository configuration and GitHub agree on `alexgoodswyfft/Crucible`, base `main`, head `feature/cru-17-adr-skill`. Connector and CLI identity searches found no matching PR in any state at preflight. No review submission, merge, decision acceptance or additional ticket write is authorized.

Publication plan: recheck the final four-file diff and required checks, commit only those files, normally push only the task branch, create the scoped draft and independently read back repository, URL, head SHA/branch, base, draft state and title/body. Record final commit/PR/hosted observations in the chat and PR rather than a self-referential commit. Local skill behavior and existing architectural contracts are unchanged by this handoff update. Final source and hosted results remain separate evidence; the original comment accurately describes its prepublication checkpoint.

Posted exact comment:

> Implemented crucible-adr locally on feature/cru-17-adr-skill from 53c9293: focused skill, README invocation and A1-A5 scenario guidance. CRU-8/12 and transitive CRU-9/6 refreshed Fixed; existing ADR/workflow contracts retained. Fresh isolated evaluators produced a six-section Submitted proposal with realistic alternatives, disadvantages, production/recovery consequences, evidence limits and concrete revisit criteria. Proposal/missing-type/duplicate cases made zero write attempts; missing ADR type yields administrator handoff. Approved fake recording created exactly one Submitted ADR and two correctly directed/read-back links without repeated approval. Denied create stopped with no links; timed-out stored create reconciled without duplicate; unavailable reads left outcome unknown with no retry/dependent writes. Semantic duplicate on page two was reused. Parent verified all seven persisted effects and preserved repository/user bytes. Metadata, portable links/content and actual installed root/nested discovery passed. All configured local quality gates passed on SDK 10.0.116: Release build zero warnings/errors, tests 1/1; four existing low npm advisories remain. Independent review found no actionable issue. No product/configuration change or new ADR required. Learning: drivers and evidence make trade-offs reviewable; proposal recording is distinct from acceptance, and uncertainty requires reconciliation. Simulation does not prove live integration, automatic selection or CRU-18 rehearsal. Change is locally prepared and uncommitted; publication, hosted CI, merge and authoritative acceptance are pending, not claimed.

## CRU-18: End-to-end workflow rehearsal

This section records the December 11, 2026 prepublication checkpoint. Later publication, CI, merge and ticket observations must be recorded separately against their actual revisions. On resume, the YouTrack MCP was unavailable, so December 10 ticket observations below were not refreshed; current ticket readback and writes remain pending MCP access.

### Scope and execution plan

Source `a30a593`; clean isolated branch `feature/cru-18-workflow-validation`. The assigned contract is a small non-product change through implementation, local checks, PR creation/review, hosted CI, authorized merge and ticket evidence/acceptance, plus an M1 planning dry run with zero future-ticket writes. Plan mode is unavailable; this checklist is the execution plan.

Expected change: add a concise README contributor delivery sequence linking existing authoritative guidance. Boundaries: README and this execution record; a read-only M1 proposal stays in ignored local artifacts until reviewed for inclusion. Exclusions: product behavior, architecture changes, dependencies/tool pins, infrastructure, future backlog writes and unrelated historical evidence. No new ADR is needed for navigation/documentation.

Preflight initially stopped because required CRU-17 was Submitted despite merged PR #11 and successful hosted checks. The user reconciled acceptance; fresh YouTrack read on December 10, 2026 confirms Fixed. This was a real dependency gate, with no dependent implementation or external write attempted before resolution. Seven direct prerequisites are CRU-7, CRU-11 and CRU-13 through CRU-17. Open hierarchy parents alone do not block delivery.

- [x] Retrieve CRU-18, live schema, dependency states, instructions and lessons; inspect and attach isolated checkout.
- [x] Confirm CRU-17 acceptance by fresh authoritative read after maintainer resolution.
- [x] Inspect prerequisite outcomes/decisions and map acceptance evidence.
- [x] Implement the small README contributor sequence after scope check-in.
- [x] Produce and review the M1 dry-run proposal against all existing backlog records.
- [x] Verify relative links, consistency, portability and the complete diff; run all quality-guide commands.
- [x] Obtain independent assessment and prepare exact draft PR and ticket-evidence payloads.
- [x] Publish the scoped draft only when authorized; independently read back head/base/body/draft.
- [ ] Review the actual published PR and observe all three hosted CI checks on its final head.
- [ ] Verify exact head/base, checks and review conditions before a separately authorized merge.
- [ ] Verify merged revision; record approved YouTrack evidence and acceptance with readback.
- [ ] Account for every M0 exit criterion and leave M1 implementation gated until M0 is confirmed.

### CRU-18 verification and review

The nine-line README addition connects task/dependency retrieval, scoped implementation, full checks, PR preparation, exact-revision review, CI, authorized merge and ticket evidence. Parent inspected the entire delta; historical checklist bytes and all runtime/configuration files are preserved. A single navigation section reusing existing contracts is simpler than another workflow document. Revisit it when the authoritative delivery sequence changes; no architecture decision is introduced.

Every direct prerequisite is Fixed after the maintainer's CRU-17 reconciliation. Full issue descriptions and available comments were read; prerequisite outcomes are present in merged README/skills, the workflow/quality contracts and delivery evidence. Independent live relationship searches covered every page and traced CRU-7 to CRU-6; CRU-11 to CRU-10/6; CRU-13 to CRU-12; CRU-14 to CRU-12/10; CRU-15/16 to CRU-12/11; CRU-17 to CRU-12/8; CRU-10 to CRU-9/6; CRU-12 to CRU-9/8; and CRU-9 to CRU-8/6. CRU-8 has no prerequisite. All are Fixed with no cycle or unresolved reference. CRU-19 explicitly records Alex's accepted xUnit v3/MTP decision; current central pins and dependency direction remain unchanged. Some older evidence is local-only; this run executes the current baseline afresh.

| Command/check | Observed result on the README and execution-record delta |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 packages, four inherited low advisories. |
| `dotnet --version` | 10.0.116, matching `global.json`. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed: 14 Markdown files, YAML formatting/parsing and actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed, zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, zero failed/skipped; no fallback. |
| `node artifacts/check-docs.cjs README.md tasks/todo.md` | Passed relative links/anchors, strict UTF-8/LF/final newline, portable paths/URLs and original historical checklist preservation. An initial helper regex falsely matched an HTTPS scheme as a drive path; corrected the probe and reran successfully. |
| `git diff --check` | Passed. |

The existing .NET smoke test proves assembly loading only; direct documentation/link/consistency review assesses this change. Publication, hosted CI, merge and ticket acceptance are pending. Initial identity search across all PR states found no matching head/base. GitHub integration cannot read branch protection (403); existing maintainer CLI read returned 404, explicitly "Branch not protected". Rulesets readback is empty. No remote administration change was attempted. Therefore required-check enforcement is unverified; verify all three successful CI jobs before any authorized merge and retain this limitation in M0 evidence.

Independent read-only review of the complete two-file candidate, full M1 proposal, current task/schema/direct dependencies and accepted CRU-19 found no actionable finding. Reviewer personally reran Markdown, links/anchors, content/preservation and whitespace checks; broader .NET/full-lint results remain parent-executed evidence. A Python helper was unavailable through the Windows Store alias; the reviewer used a passing native PowerShell link check instead. Local report is ignored `artifacts/cru18-review.md`. Exact draft body and prepublication evidence text are prepared in ignored `artifacts/cru18-pr-body.md` and `artifacts/cru18-prepublication-evidence.md`; neither has been posted. Reassess the actual published revision before claiming PR review.

### CRU-18 M1 planning dry-run result

A focused independent planner applied `crucible-plan` to the actual roadmap, live schema and all 19 visible CRU records, including full descriptions, available comments, parentage, dependencies and accepted CRU-19. Search returned `hasNextPage: false`; semantic comparison found no existing M1 Epic/Feature/Task or manifest/template decision to reuse. Existing CRU-6 through CRU-17 provide foundation/workflow capabilities and CRU-19 supplies the accepted test-runner choice; none should be recreated or reparented. CRU-18 supplies the pending M0 exit evidence. A separate reviewer checks the resulting proposal, not just the planner's conclusions.

The following is a conditional proposal, not a second live backlog or permission to implement M1. Stable labels are not issue keys. Every proposed record targets CRU with initial State Submitted; no assignee, estimate, date or version is invented. Exclude deployment, Pulumi, Docker/cloud lifecycle, external registries, extra service kinds and M2+ operations. Keep CLI parsing/presentation separate from Core orchestration; create no speculative project. Each Task must provide success/failure evidence, full repository gates, reviewed revision, limits and learning in its eventual authorized YouTrack handoff.

| Label / action | Type / proposed parent | Title, objective and acceptance |
| --- | --- | --- |
| M1-E / create | Epic / none | First golden path: from a clean temporary directory, initialize workspace, discover the API template, scaffold one service, validate its manifest, restore/build/test generated output and run its documented HTTP endpoint with owned cleanup. This is the roadmap's M1 exit gate. |
| M1-F1 / create | Feature / M1-E | Initialize and validate a local workspace: T1/T2 pass through public CLI commands, useful diagnostics, accepted schema and preservation of unrelated files. |
| M1-F2 / create | Feature / M1-E | Discover and scaffold the first API template: T3-T6 produce buildable, tested, runnable source whose manifest and generated output agree. |
| M1-T1 / create | Task / M1-F1 | Initialize a workspace: implement only D1-approved command/empty representation; read back success, test help/exit/error behavior, repeated initialization and occupied/invalid targets without silent overwrite. Test Core and actual CLI contracts. |
| M1-T2 / create | Task / M1-F1 | Validate service manifests: prove valid empty/service cases and useful errors for malformed input, unsupported versions, missing values, duplicate identities and escaping paths under D1 policy; validation must preserve file bytes. |
| M1-T3 / create | Task / M1-F2 | Discover the built-in API template: list stable D2-approved identity/metadata; unknown identifiers fail usefully; discovery makes no output files or external registry calls. |
| M1-T4 / create | Task / M1-F2 | Generate and register an API service: generated output restores/builds and manifest paths validate; invalid names/paths, duplicate identity, unknown template, occupied destination and controlled failure preserve existing files and approved output/manifest consistency. |
| M1-T5 / create | Task / M1-F2 | Include meaningful generated API tests: use accepted CRU-19/D2 policy; prove API success/boundary behavior and deliberately break it in disposable generated output to observe a failing test. Compilation alone is insufficient. |
| M1-T6 / create | Task / M1-F2 | Verify/document M1 end to end: real public commands, generated restore/Release build/tests, owned local process and HTTP response; test invalid/repeat-create paths, bound startup/HTTP timeouts and clean only owned output/processes. Exercise deterministic CI path where supported and expose unavailable prerequisites. |
| M1-D1 / create | ADR / none | Define the first versioned workspace, manifest and public command contract; proposed Submitted decision, not accepted design. |
| M1-D2 / create | ADR / none | Select the built-in API template and generation boundary; proposed Submitted decision, not accepted design. |

Exact proposed dependencies (delivery `depends on` prerequisite): E depends on CRU-18; T1 on CRU-18/D1; T2 on T1/D1; T3 on CRU-18/D2; T4 on T1/T2/T3/D2; T5 on T4/D2; T6 on T1/T2/T3/T4/T5. Proposed hierarchy is exactly the table. Proposed traceability: D1 `relates to` E/F1/F2; D2 `relates to` E/F2; T5 `relates to` CRU-19. No cycle or undefined label exists. After recorded M0 completion and relevant decisions, T1/T3 may proceed independently, then T2, T4, T5 and T6. Decision acceptance does not complete delivery work. Refine a Task after decisions if it exceeds session-sized scope.

| Required ADR section | M1-D1 proposal | M1-D2 proposal |
| --- | --- | --- |
| Context | Initialization/validation/registration need a persisted public contract; filename, format/version, identity/path, overwrite and CLI diagnostics are unsettled. | Discovery/generation need identity/version, template source/substitution, side-effect ownership and generated SDK/package/test policy. |
| Alternatives | Versioned JSON uses built-in parsing but lacks comments; YAML adds authoring familiarity with parser/ambiguity cost; directory inference removes a file but loses the explicit declarative contract. | Built-in file templates have bounded dependencies but require substitution/upgrade maintenance; .NET template tooling reuses mature generation with subprocess/SDK compatibility cost; remote registries add trust/network/versioning beyond M1. |
| Rationale | Evaluate minimal versioned JSON first; this is unaccepted. Review empty/one-service examples, concrete syntax/exit behavior, unknown-field/version/path rules and update failure behavior before selecting a contract. | Compare built-in files and SDK tooling against one actual service example before recommendation/acceptance. Select the smallest maintainable option meeting runnable/tested output and existing project boundaries; exclude remote registries. |
| Consequences | Versioning/diagnostics add work; containment and failure policy protect developer files. Do not claim crash durability from rename or add provider/secrets fields speculatively. | Either option must avoid overwrite, maintain manifest consistency, propagate errors/cancellation and verify generated dependencies. Separate network restore from generation; no undeclared runtime requirements or speculative projects. |
| Learning | Inspection proves the contract is absent; no parser/path/crash experiment was executed and JSON superiority is unproven. | Current CLI references Core; no generation implementation or comparison has been exercised. Bootstrap smoke/CI evidence does not prove generated API behavior. |
| Revisit Criteria | Before a new service kind/schema migration; after material editing/path problems; when update/recovery needs exceed accepted policy. | Before a second template family/external source; after substitution correctness or SDK compatibility failures; when measured maintenance/process cost changes the trade-off. |

The full local proposal is retained in ignored `artifacts/m1-dry-run.md`; this record condenses its reviewed payloads. Proposed batch: eleven creates (one Epic, two Features, six Tasks, two ADRs) plus only the hierarchy/dependency/traceability links stated above. No updates to reused records, decision acceptance, state transitions or M1 implementation are proposed. Before any separately approved batch, refresh schema/backlog/decisions/CRU-18 evidence, deduplicate, map labels to returned keys, create approved parents before children, read back full fields/content/state/parent, then apply/read back approved relationships. Stop/reconcile uncertainty before dependent writes.

Actual planning effect: one ignored proposal file, zero YouTrack issue/draft/comment/link/state write attempts and zero GitHub writes. Parent will record any later CRU-18 publication separately. Read-only planning is complete; M1 implementation and future ticket creation remain gated on M0 confirmation, relevant decision acceptance and their own scoped authorization.

### CRU-18 learning and pending handoff

The dependency gate demonstrated why merged files and green CI cannot replace current task acceptance: CRU-17 was still Submitted until maintainer reconciliation. A useful dry run compares outcomes across the full backlog and surfaces unresolved public contracts before product edits. Two focused decision proposals preserve review of real trade-offs without inventing accepted architecture. Local checks, independent review, publication, CI, merge and ticket acceptance remain distinct observations.

Prepared publication target: `alexgoodswyfft/Crucible`, base `main`, head `feature/cru-18-workflow-validation`, draft, title `CRU-18 Document and rehearse the contributor delivery workflow`. Only README and this execution record are intended. Scoped commit/push/draft publication, any remote review submission, merge and YouTrack writes require applicable authorization under the workflow contract. M0 acceptance cannot yet be claimed: actual publication/PR review/hosted CI/authorized merge and authoritative ticket evidence are outstanding, and required-check enforcement remains unverified. Do not start M1 from this planning result.

### CRU-18 publication and hosted verification checkpoint

On December 11, the user authorized committing/pushing the two reviewed files and opening the scoped draft. Published [PR #12](https://github.com/alexgoodswyfft/Crucible/pull/12) from `b3c773d769abbaffd0a050d78092734c03605ef7` to `main` at `a30a593`. The GitHub integration rejected creation with 403; connector and maintainer CLI searches both confirmed no partial PR before the existing authenticated CLI created the same authorized draft. Independent connector readback verified repository, head/base, draft, title/body and exactly README plus this execution record. The local lesson recording the user's MCP preference was preserved outside the authorized publication.

- [x] Publish the scoped draft and verify its actual identity/content.
- [x] Independently assess the published two-file revision and preserve unrelated local work.
- [x] Observe successful `ci-dotnet`, `ci-lint` and `ci-report` on the initial published head: [CI run 48807735011](https://github.com/alexgoodswyfft/Crucible/actions/runs/48807735011).
- [ ] Refresh current ticket/dependencies through the requested YouTrack MCP.
- [ ] Verify final head/base/checks/review conditions, then obtain and perform a separately authorized merge.
- [ ] Record approved final ticket evidence/acceptance and confirm M0 before M1 implementation.

Independent actual-PR assessment retrieved the complete published delta/discussions and confirmed it matches the reviewed candidate. No actionable finding; build/report logs show zero warnings/errors, 1/1 tests, TRX upload and Markdown summary generation. Visual Summary rendering was not inspected. The read-only report is retained locally at `artifacts/cru18-published-review.md`; no GitHub review was submitted. The local M1 dry run attempted no future-backlog writes.

The resumed session's YouTrack MCP initialization failed and tools remained absent even after the local service was reachable. The user requested MCP preference; browser fallback stopped. No ticket refresh/write is claimed and no alternate ticket API or browser mutation was used. Merge, ticket acceptance and M0 completion remain pending. This evidence-only follow-up changes only the execution record; final head, narrow follow-up review and hosted checks belong in the chat/authorized ticket evidence to avoid a self-referential commit.

## CRU-29: Workspace, manifest and M1 CLI proposal

### Scope and plan

Source `2d90521`; clean isolated branch `feature/cru-29-workspace-contract`. CRU-29 is an existing Submitted ADR, not a product implementation task. Plan mode is unavailable in this host; this checklist records the plan. Expected result: a six-section proposal with concrete valid/invalid manifests, exact command/help/exit examples, parser comparison and explicit path/write policies. YouTrack remains authoritative; the repository document is a review attachment, not an accepted parallel decision.

Boundaries: `docs/proposals/cru-29-workspace-contract.md`, its examples/isolated evidence, and this checklist. Exclude product commands, new production dependencies, CRU-30 delivery, acceptance and merge. CRU-18 is Fixed with M0 exit evidence. CRU-29 has no required prerequisite; CRU-30 remains Submitted and coordinated registration/template details require joint review. Preserve CLI to Core direction and accepted CRU-19.

- [x] Read task, related delivery contracts, decisions, instructions and lessons; inspect and attach isolated checkout.
- [x] Compare manifest formats and CLI parser approaches using current primary sources and disposable probes.
- [x] Prepare complete contract examples, diagnostics, containment/casing/link rules and normal failure semantics coordinated with CRU-30.
- [x] Review the proposal independently; resolve concrete gaps without implementing dependent product tasks.
- [x] Run document/example checks and all quality-guide gates; record scope, evidence and limitations.
- [x] Commit/push the scoped change and publish/read back a draft PR targeting `main` under the requested development workcycle.
- [x] Observe initial published-head hosted checks and record the full CRU-29 proposal without accepting it; record final revision/CI evidence in the authoritative ticket handoff.
- [x] Leave PR unmerged and ADR acceptance pending joint review with CRU-30.

### Review and evidence

The [review attachment](../docs/proposals/cru-29-workspace-contract.md) proposes strict versioned JSON and System.CommandLine 3.0.1 in CLI only, with concrete empty/one-service fixtures, invalid cases, help/exits, explicit workspace selection, portable identity/path/link policy and output-first/manifest-last ordinary failure semantics. No product, dependency, project or roadmap change is made. CRU-30's template/catalog/generator choice remains open; the shared boundary must be reconciled in joint review, not implicitly accepted here. YouTrack remains authoritative.

Parent inspected current task, related work, accepted CRU-19, CRU-18 M0 evidence and all three existing ADR records; there is no other workspace/CLI decision to reuse. No issue creation, link change, CRU-30 write or acceptance is included. The user authorized this development workcycle, including scoped PR preparation/publication, and explicitly prohibited merge before joint CRU-29/CRU-30 review and acceptance.

| Check | Observed local result |
| --- | --- |
| `dotnet --version` | 10.0.116, matching the pin. |
| `npm ci --ignore-scripts` | Passed; 89 packages; four inherited low advisories remain as documented in the quality guide. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed all three projects. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed Markdown, YAML and actionlint 1.7.12. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed, zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, zero skipped; no fallback. This is assembly smoke coverage only. |
| `node artifacts/check-cru29.cjs` | Passed two JSON fixtures, six ADR sections, relative links, UTF-8/LF/control-character checks, portable new content and byte-for-byte historical checklist prefix preservation. |
| `git diff --check` | Passed; repeat on the final staged delta before publication. |

Disposable experiments and their limits are recorded in the proposal's Learning section. Native JSON syntax, a real Windows junction and the sibling-prefix pitfall were exercised. A precommit failure model does not prove generator/replacement safety. The separate parser probe built against 3.0.1 and exercised 36 processes; it exposed native colon forms, informational precedence, directive consumption and option-like string values, which are explicit in the proposed policy. Production parser adaptation, Unix link behavior, cancellation, registration failures and generated API behavior remain delivery-task obligations after acceptance.

Learning: explicit contracts must account for library defaults and filesystem semantics rather than infer behavior from names. Strict parsing is available in the pinned platform, but path containment and mutation consistency still need domain rules and real delivery tests. The smallest coherent result here is a reviewable proposal, with no premature product scaffolding. The publication checkpoint below records the later development stages; merge and maintainer acceptance remain intentionally pending.

Independent review read live CRU-29/30, CRU-23 through CRU-26, accepted CRU-19 and CRU-18 evidence, plus the complete candidate and disposable experiment source/results. It found two P2 wording gaps: uncertain replacement could not support a blanket original-byte guarantee, and temporary-manifest cleanup needed explicit ownership/reporting. Both were corrected and independently reread with no remaining actionable findings. Final proposal SHA-256 at that review: `A79AD1169C3372941AC5865159C8165ECEA9D0D57F9BCFF77C6042661ABBFBF6`. Reviewer personally checked JSON examples, relative link, final newline and whitespace; full quality gates are parent-executed evidence. Parent reran Markdown/document checks after the edits. No remote review approval is implied.

### CRU-29 publication checkpoint

On December 11, 2026, published [draft PR #13](https://github.com/alexgoodswyfft/Crucible/pull/13), proposal head `c00e64e759d836fea6736badbe547eedd6fbd855`, base `2d905215686cbc846f7454cf60387ed93f876a34`, repository `alexgoodswyfft/Crucible`, head branch `feature/cru-29-workspace-contract`, base `main`. Connector readback verified open/draft/unmerged identity, exact head/base/title/body and the two-file scope. Integration creation returned 403 (resource not accessible); connector and authenticated CLI searches both confirmed no partial PR before CLI created the same authorized draft. No permission change, force push or merge was attempted.

All three hosted jobs, `ci-dotnet`, `ci-lint` and `ci-report`, passed on that proposal head: [CI run 48842200995](https://github.com/alexgoodswyfft/Crucible/actions/runs/48842200995). This records job conclusions, not visual report inspection or required-check enforcement. The full six-section recommendation was recorded in CRU-29's description through YouTrack MCP and independently read back byte-for-byte; Type ADR, State Submitted and existing relationship counts were preserved. CRU-30 was not modified. Both decisions still require maintainer joint review and an explicit acceptance outcome.

This evidence-only checklist follow-up leaves the reviewed proposal hash unchanged. Final published head/base/readback, independent actual-PR assessment and hosted checks for that follow-up belong in the authoritative ticket handoff and chat, avoiding a self-referential commit. No product behavior or accepted contract is claimed; linked delivery tasks remain gated on the decisions.

### CRU-29 joint-review correction plan

The user authorized fixing the two P2 findings, updating affected proposals/PRs and rerunning combined verification. Plan mode is unavailable; this checklist records the plan. Expected behavior: the fully serialized appended manifest must satisfy the reader's bounds before mutation, and the paired documentation must pass lint together. Scope: this proposal/checklist, shared prevention lessons, the coordinated CRU-30 proposal/checklist and existing PR/ADR descriptions. Exclude product implementation, new dependencies, state acceptance and merge. Both ADRs remain Submitted and both PRs unmerged.

- [x] Refresh current heads/base, proposal records, schema and clean worktree ownership.
- [x] Specify bounded candidate serialization, diagnostics/preservation and meaningful boundary fixtures.
- [x] Reconcile CRU-30's shared protocol and qualify its duplicate checklist headings.
- [x] Independently review both corrections and run all quality-guide commands on their combined tree.
- [x] Prepare scoped commits and publication/evidence payloads; final remote revisions/checks/readback are recorded in the authoritative ADR/PR handoff rather than a self-referential commit.

### CRU-29 correction verification and handoff

The complete serialized candidate now passes declaration/schema/depth and inclusive 1,048,576-byte checks before any generation or temporary write. Bounded serialization includes formatting/final newline; rejection uses `CRU-SCHEMA`/exit 1 and preserves original bytes with no staging/final output/temporary manifest. The protocol writes those same checked bytes. CRU-26 retains exact-limit/over-limit, normalization-only expansion, append expansion and accepted-readback delivery obligations; no product implementation is introduced. CRU-30 adopts the same preflight and its headings are qualified. Shared lessons capture both root causes.

Independent correction review found no remaining actionable findings, confirmed shared ordering/preservation/diagnostics, reconstructed zero duplicate headings and checked both diffs. Parent inspected all changed content. On the combined corrected snapshot, every quality-guide command passed: `npm ci --ignore-scripts`; `dotnet restore Crucible.slnx -p:Configuration=Release`; `dotnet format Crucible.slnx --verify-no-changes --no-restore`; `npm run lint` (16 Markdown files, YAML and actionlint 1.7.12); `dotnet build Crucible.slnx --configuration Release --no-restore`; `dotnet test --solution Crucible.slnx --configuration Release --no-build`; and `git diff --check`. SDK 10.0.116; build zero warnings/errors; smoke test 1/1 with no failed/skipped/fallback. Four inherited documented low npm advisories remain.

This proves documentation integration and the unchanged bootstrap baseline, not future product registration safety. Final evidence-only edits/pinned cross-reference receive renewed document/lint/whitespace checks. Publication/readback and final-head hosted CI belong in the authorized PR/ADR descriptions and chat; prior proposal hashes/revisions above remain historical. Neither merge nor decision acceptance is authorized. Both ADRs remain pending explicit maintainer approval.
