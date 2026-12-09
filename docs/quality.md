# Formatting and quality checks

Run checks from the repository root with the SDK pinned in [global.json](../global.json), Node.js 22 or newer and PowerShell 7 (`pwsh`). CI uses Node 24.14.0; npm 11.11.1 was used for local verification. Node and PowerShell are quality-tool dependencies, not requirements for running Crucible.

## Install and check

Install the exact development-tool dependency graph from the committed npm lockfile. Restore .NET packages using Release policy, then run each check:

```sh
npm ci --ignore-scripts
dotnet restore Crucible.slnx -p:Configuration=Release
dotnet format Crucible.slnx --verify-no-changes --no-restore
npm run lint
dotnet build Crucible.slnx --configuration Release --no-restore
dotnet test --solution Crucible.slnx --configuration Release --no-build
git diff --check
```

Every command must succeed. In automation, stop on a nonzero exit code. A successful formatter check does not replace a Release build: some analyzer diagnostics have no automatic code fix. The [CI workflow](../.github/workflows/ci.yml) runs these .NET and lint gates. Required-check protection and live verification are separate from the workflow file.

`NuGet.Config` clears inherited package sources and selects nuget.org, where all current dependencies are published. This makes restore independent of personal feeds and avoids NU1507 with central package management. Review source configuration when a private dependency is actually needed; do not suppress the warning or disable auditing to pass a gate.

## GitHub Actions

The `CI` workflow has two uniquely named checks: `ci-dotnet` and `ci-lint`. It runs for every PR targeting `main`, including documentation changes, and for pushes to `main`. It does not also run feature-branch pushes. Superseded runs of the same PR are canceled; each `main` push has its own concurrency group.

Both jobs use standard `ubuntu-latest` runners with 15-minute timeouts, following GitHub's current stable Ubuntu image. The .NET SDK comes from `global.json`; Node is pinned to 24.14.0 and action references use full commit SHAs with release comments. The OS image and PowerShell are GitHub-maintained rather than immutable; environment versions are recorded in logs. Revisit an explicit OS-version pin only for a demonstrated compatibility requirement. Caches are disabled initially. Revisit caching when measured restore times justify it; setup-dotnet's package cache requires a separate NuGet lockfile policy.

Permissions are explicitly `contents: read`, checkout does not persist credentials, and no repository secrets or privileged report publisher are needed. Fork PRs may require a maintainer to approve the run. A test or lint failure fails its check; there are no path-based skips or `continue-on-error` exceptions.

### Test reports

The .NET job runs the solution through the existing xUnit/Microsoft.Testing.Platform runner and its bundled TRX reporter. It removes the expected old report before testing, validates the new report with [Test-TestReport.ps1](../scripts/Test-TestReport.ps1), and uploads `test-results` with seven-day retention. Validation and upload also run after failed tests, without replacing their failed status; canceled or skipped tests do not upload a report. Missing, empty, malformed or zero-execution reports fail validation.

For a local report, first remove any previous `artifacts/test-results/Crucible.Core.Tests.trx`, then run:

```sh
dotnet test --solution Crucible.slnx --configuration Release --no-build --results-directory "$PWD/artifacts/test-results" --report-xunit-trx --report-xunit-trx-filename Crucible.Core.Tests.trx
pwsh -NoProfile -File scripts/Test-TestReport.ps1
```

Check both exit codes independently. Report validation intentionally accepts a structurally valid failed-test report so it can be uploaded; the test command owns the pass/fail result. Do not use VSTest's `--logger trx` with this runner. There is one test project today; use distinct report paths when adding modules.

On a workflow run page, inspect each job's logs and download the `test-results` artifact. Confirm TRX counters/test identity against the log, including a failing run. The single current smoke test proves Core assembly loading, not product behavior. A local pass does not verify hosted execution or artifact upload. If solution execution fails, diagnose it directly; do not hide it behind an automatic direct-assembly fallback.

### Merge protection

Workflow files do not enable required checks. With explicit authorization, configure `main` protection using the check contexts actually produced by GitHub Actions: `ci-dotnet` and `ci-lint`. Proposed policy requires PRs, current branches and both checks, applies to administrators, and disallows force pushes/deletion without adding an approval-count requirement. Preserve any existing policy when applying this change.

After configuration, read back the active rules and check source, and observe a failing required check blocking an otherwise eligible PR. Draft status alone is not evidence of CI blocking. Restore a green final run; do not attempt a merge merely to test enforcement. Capture run/commit URLs, report evidence and remaining prerequisites on CRU-11 when authorized. Until those observations exist, required-check enforcement remains unverified.

## C# and repository formatting

[Workleap .NET Coding Standards](https://github.com/workleap/wl-dotnet-codingstandards) 2.0.9 is pinned in `Directory.Packages.props` and referenced privately from `Directory.Build.props` for every .NET project, including tests. It imports C# conventions and analyzers without becoming a consumer-facing dependency. Preserve its rules instead of maintaining another analyzer catalog.

`.editorconfig` specifies UTF-8, LF, final newlines and whitespace policy, with two-space indentation for project/configuration files and Markdown. Workleap supplies four-space C# indentation and C# conventions. `.gitattributes` keeps text checkouts on LF across operating systems. No broad source or document reformat is part of this adoption.

To fix C# formatting, scope changes to the affected files and review the diff:

```sh
dotnet format Crucible.slnx --no-restore --include src/Crucible.Cli/Program.cs
```

Keep the SDK, target framework, nullable reference types and implicit-using choices in their existing project settings. Upgrade the SDK and Workleap deliberately and review changed diagnostics together.

## Markdown and YAML

| Command | Coverage |
| --- | --- |
| `npm run lint:markdown` | Markdown structure/style via markdownlint-cli2 0.24.2. |
| `npm run lint:yaml` | YAML parsing and formatting via Prettier 3.10.2, including dot directories such as `.github/workflows`. |
| `npm run lint:actions` | Pinned actionlint workflow validation through PowerShell 7. |
| `npm run lint` | Markdown, YAML and Actions checks, stopping on the first failure. |
| `npm run format:yaml` | Formats matching YAML files in place; review the diff. |

The quoted globs are expanded by the tools, so checks behave consistently in PowerShell and POSIX shells. Generated outputs and `node_modules` are excluded. YAML checks include the maintained workflow under `.github/workflows`; an empty match remains valid for checkouts without YAML files.

Markdownlint uses its default rules except MD013 (line length). Prose is soft-wrapped, and tables and command examples may have long lines; disabling that rule avoids unrelated mass reflow. Other violations remain failures. Markdown hard line breaks may use two trailing spaces. Fix specific Markdown files manually or run `npm run lint:markdown -- --fix` and review all resulting changes.

Prettier does not detect duplicate mapping keys or validate GitHub Actions schemas/expressions. The separate actionlint gate checks workflow syntax, expressions and job/step references; neither tool proves hosted behavior. Prettier was selected over a Python/yamllint toolchain or an ESLint plugin stack for YAML parsing/formatting. Markdownlint adds structural rules. Exact versions and the lockfile avoid floating tool versions.

[Invoke-ActionLint.ps1](../scripts/Invoke-ActionLint.ps1) pins actionlint 1.7.12 and supports Windows/Linux x64 or arm64. It downloads the platform archive from the upstream release into ignored `artifacts/tools`, verifies its recorded SHA-256 on every invocation, and re-extracts it before use. The hashes were checked against the [release checksums](https://github.com/rhysd/actionlint/releases/tag/v1.7.12). It needs network access on first use and fails on a checksum mismatch; remove only the named cached archive and retry. Run `npm run lint:actions` from either platform using the same version.

Optional ShellCheck/Pyflakes integrations are explicitly disabled to avoid machine-dependent results; actionlint's own workflow checks remain enabled. This avoids adding Go, Docker or separately versioned external linters. Revisit those integrations if embedded shell/Python scripts become complex, and revisit the actionlint pin when new Actions syntax or action inputs need support. Update action SHAs/tool digests deliberately with release and integrity verification, then rerun positive/negative checks.

## Severity and exceptions

| Gate | Policy |
| --- | --- |
| .NET development build | Workleap warning-level diagnostics are reported as warnings; error-level diagnostics still fail. |
| .NET Release build | Compiler/analyzer and MSBuild warnings are errors under Workleap's defaults. |
| .NET CI build | Workleap promotes compiler/analyzer warnings to errors when CI is detected; use Release for the complete gate. |
| NuGet audit | Workleap audits direct/transitive packages, including low-severity advisories; audit warnings fail Release/CI. |
| C# format check | Any required formatting/code-fix change at the default warning/error severity fails verification. |
| Markdown/YAML checks | Any enabled Markdown rule, YAML parse error or formatting mismatch fails; no warning-only bypass. |
| GitHub Actions checks | Any enabled actionlint diagnostic fails; no ignored workflow errors. |

Do not set `TreatWarningsAsErrors=false`, disable auditing or apply blanket diagnostic suppressions to obtain a pass. A necessary exception must be narrow and document its reason and removal/revisit condition next to the configuration or code.

The initial npm audit reports four low-severity entries from one [KaTeX advisory](https://github.com/advisories/GHSA-238p-pmpm-9mq7) propagated through markdownlint's math dependency. These tools are development-only. Markdownlint tokenizes math without calling KaTeX's HTML renderer; source inspection and a probe that makes `renderToString` throw confirmed that math linting does not invoke it. Keep the supported dependency graph rather than forcing KaTeX outside its upstream version range or downgrading the CLI through `npm audit fix --force`. Revisit when upstream accepts patched KaTeX, if severity changes, or before introducing HTML rendering. This is a recorded tooling risk, not a suppression or a claim of a clean npm audit.

## Verify failure behavior

Use temporary files or changes in an isolated worktree, inspect the diagnostic and nonzero exit code, then restore them before final checks:

| Probe | Expected check/result |
| --- | --- |
| Add extra spaces inside a C# invocation | `dotnet format ... --verify-no-changes` fails with `WHITESPACE`. |
| Add `Console.WriteLine(DateTime.Now);` in the CLI | Debug build reports `RS0030`; Release build fails with `RS0030`. |
| Add a Markdown file containing `#Broken heading` | Markdown check fails with `MD018`. |
| Add valid, formatted YAML under `.github/workflows` | YAML check succeeds. |
| Replace it with `jobs: {test: {runs-on: ubuntu-latest}}` | YAML check fails for formatting. |
| Replace it with `services: [` | YAML check fails with a syntax error. |
| Use an invalid expression context in a workflow | actionlint fails with the context/line diagnostic. |
| Temporarily change the smoke test's expected assembly name | Tests fail and a failure TRX is still produced. |
| Validate a missing, empty, malformed or zero-execution TRX | Report validation exits nonzero. |

Use real YAML files for failure probes. The pinned Prettier version can print a parse error yet exit successfully for malformed YAML supplied through stdin with `--check`; the repository commands check files and were verified to return nonzero. No invalid fixtures should remain in the normal lint inputs.
