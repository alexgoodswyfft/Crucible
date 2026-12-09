# CRU-10: Formatting, analyzers and lint gates

## Plan

- [x] Read task/dependencies, merged engineering guidance and current tooling; both prerequisite tasks are Fixed.
- [x] Pin Workleap centrally and apply privately to all .NET projects; establish repository EditorConfig and reproducible package sources.
- [x] Add locked development-only Markdown and YAML checks with deterministic commands.
- [x] Document commands, severity policy, tooling alternatives, trade-offs and revisit criteria; refresh stale root instructions.
- [x] Prove a valid checkout passes and targeted C# formatting, analyzer, Markdown and YAML violations fail; restore each probe.
- [x] Run final Release build/tests, lint and diff checks; obtain independent review and record evidence/remaining risks.
- [x] Obtain the requested fresh-context subagent review and resolve its findings.
- [x] Refresh verification and review the final staged change.
- [x] Prepare the reviewed change for authorized draft PR publication; report the resulting PR in the chat.

## Specification

- Work in attached `feature/cru-10-quality-gates` worktree based on merged CRU-9. Preserve unrelated main-checkout changes.
- Pin stable Workleap.DotNet.CodingStandards using central package management, keep it private, and preserve .NET 10/nullable/implicit-usings choices. Use upstream diagnostics and warning-to-error behavior rather than duplicating rules.
- Configure whitespace/encoding and non-C# indentation in `.editorconfig`; avoid mass formatting existing documents.
- Use exact pinned markdownlint-cli2 and Prettier development dependencies with npm lockfile. Evaluate YAML as syntax/format checking with no schema/semantic guarantee; permit no YAML files while still validating any added YAML.
- Document bootstrap and separate deterministic check/fix commands, diagnostic severities and scope. Choose a single repository NuGet source to eliminate machine-dependent NU1507 warnings rather than suppressing warnings.
- Introduce only tooling and minimal changes required to pass its checks. No product behavior, architecture, CI workflows or branch-protection configuration changes (CRU-11).
- Negative probes must fail the expected gate for the expected reason, then be removed/restored before final checks. Keep durable verification evidence here; YouTrack evidence/status and publication remain separate authorized writes.

## Review and verification

### Implementation and decisions

- Workleap 2.0.9 (latest stable at implementation) is centrally pinned and privately referenced for all three projects, preserving framework/compiler settings and upstream analyzer severities. No source reformat or diagnostic suppression was needed.
- EditorConfig and Git attributes set UTF-8/LF and configuration indentation. C# conventions remain owned by Workleap. Root instructions/README now point to `docs/quality.md` rather than describing enforcement as future work.
- Repository `NuGet.Config` selects the single public source used by all current dependencies. Restore and Release build now have no NU1507 warnings, without changing personal feeds or suppressing diagnostics.
- Exact-pinned markdownlint-cli2 0.24.2 and Prettier 3.10.2 are development-only; `npm ci --ignore-scripts` reproduces the committed lockfile. Markdownlint inherits Git ignores and disables only MD013 to preserve soft-wrapped prose and tables. YAML checks cover parsing/formatting, including hidden workflow paths, without claiming schema/Actions validation.
- Compared a separate Python/yamllint setup and an ESLint YAML stack; Prettier covers the current syntax/format need with fewer tools. Revisit domain linting when CRU-11 adds actual workflows. Workleap was explicitly selected by the user; these are scoped developer-tool choices with no new product architecture, public contract or deployment model, so no new ADR was opened.

### Successful checks

Host versions: SDK 10.0.115, Node 24.14.0, npm 11.11.1.

| Command/check | Result |
| --- | --- |
| `npm ci --ignore-scripts` | Passed; 89 development dependency packages installed from lockfile. Low audit risk recorded below. |
| `dotnet restore Crucible.slnx -p:Configuration=Release` | Passed without warnings. |
| `dotnet format Crucible.slnx --verify-no-changes --no-restore` | Passed without changes. |
| `npm run lint` | Passed; six Markdown files, no maintained YAML files after probes were removed. |
| `dotnet build Crucible.slnx --configuration Release --no-restore` | Passed with zero warnings/errors. |
| `dotnet test --solution Crucible.slnx --configuration Release --no-build` | Passed 1/1, zero failed/skipped; no fallback needed. |
| MSBuild property inspection | Release `TreatWarningsAsErrors`, `MSBuildTreatWarningsAsErrors`, `EnforceCodeStyleInBuild` true; `AnalysisLevel=latest-all`. |
| Document links and Git whitespace | Passed; all relative targets exist. |
| Source diff / generated ignores | `src` and `tests` unchanged; build outputs and `node_modules` ignored. |

### Failure probes

| Temporary invalid change | Observed result |
| --- | --- |
| Extra spaces in a CLI invocation | C# format verification exit 2, `WHITESPACE`. |
| `Console.WriteLine(DateTime.Now);` | Debug build exit 0 with warning `RS0030`; Release build exit 1 with error `RS0030`. |
| `#Broken heading` in a temporary Markdown file | Markdown gate exit 1, `MD018`. |
| Valid formatted YAML in `.github/workflows/quality-gate-probe.yml` | YAML gate exit 0, confirming valid input passes. |
| `jobs: {test: {runs-on: ubuntu-latest}}` in that file | YAML gate exit 1 and names the hidden-directory file. |
| `services: [` in that file | YAML gate exit 2 with `SyntaxError`. |

All probes were restored or removed before final gates. C# source was restored byte-for-byte in `finally` blocks; temporary document files were removed using explicit paths. The final Release build replaced the probe build outputs. No invalid fixtures are committed to normal lint inputs.

### Review, learning and handoff

- Independent review found no actionable correctness or scope issues. Applied its optional improvement to let Markdownlint inherit repository Git ignores rather than duplicating a partial output-exclusion list.
- Learning: a formatter is not a substitute for the analyzer build, and successful valid-input checks do not prove gates fail. Test actual files: Prettier's stdin check can print a syntax error while exiting 0; the repository's file-based command correctly exits nonzero.
- Open tooling risk: `npm audit` exits 1 with four low entries propagated from one KaTeX advisory in the Markdown tool's dependency chain. Markdownlint uses math tokenization, not HTML rendering; independent source inspection and a throwing-renderer probe confirmed that path. Avoid an unsupported override outside upstream `^0.16.0` or a forced CLI downgrade. The quality guide links the advisory and records upstream-update, severity-change and HTML-rendering revisit criteria. No npm audit suppression or claim of a clean audit.
- CI/workflow semantics and merge protection are unverified and remain CRU-11. No runtime behavior, roadmap or workflow files changed. The user subsequently authorized review and draft PR publication; final publication status is recorded in the PR and chat. No YouTrack write was performed.
- Branch/worktree: `feature/cru-10-quality-gates`, `C:/Users/Alex/.codex/worktrees/cru-10/crucible`. Reviewed changes are prepared for publication. Record acceptance evidence on CRU-10 when authorized before closing the ticket; publication and merge status remain separate.

Prepared YouTrack evidence: Configured private central Workleap 2.0.9 for all projects, root EditorConfig/LF policy, reproducible NuGet sources and locked Markdown/YAML developer tools. Documented commands/severities, alternatives, exceptions and limitations in `docs/quality.md`; refreshed root guidance. Release restore/build passed with zero warnings/errors, format and document lint passed, tests passed 1/1. Proved C# formatting (exit 2), banned API Release analyzer (exit 1), Markdown MD018 (exit 1), YAML formatting (exit 1) and syntax (exit 2) reject targeted changes; restored all probes. Independent review found no actionable issues. One low dev-only KaTeX advisory is documented (four propagated audit entries); unsupported dependency overrides were avoided. CI/merge gates remain CRU-11.

### Fresh-context review and PR

- On December 9, 2026, the user requested a subagent review in a separate context before PR creation. A new reviewer received no inherited chat history and independently inspected the tracked/untracked implementation and repository guidance.
- No actionable findings. The reviewer verified lint, C# format checking, whitespace, Workleap severity/private-reference metadata and locked dependency sources. Its external temporary probes confirmed Markdown and YAML failure behavior, including hidden-directory YAML coverage.
- Addressed its nonblocking documentation suggestion by explicitly stating that Prettier does not reject duplicate YAML mapping keys. Domain validation remains scoped to CRU-11.
- Refreshed `npm ci --ignore-scripts`, Release restore, C# format verification, documentation lint, Release build/test and local link/whitespace checks. Build passed with zero warnings/errors; tests passed 1/1. npm still reports the four low audit entries already documented above.
- Fetched `origin/main`: the branch base is current with no divergent commits. No preexisting PR or remote task branch was found. Stage only this task's files and create a draft PR; no merge is authorized.
