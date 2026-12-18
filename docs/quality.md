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

The solution tests include the M1 golden path. It invokes the CLI in a temporary workspace, restores and builds the generated API in Release, runs its six behavioral cases and probes the API on a dynamically assigned IPv4 loopback port. Local and hosted runs require SDK 10.0.116, NuGet.org access or a populated package cache, permission to start child processes and loopback HTTP. Missing prerequisites fail the scenario.

## GitHub Actions

The `CI` workflow has three uniquely named checks: `ci-dotnet`, `ci-lint` and `ci-report`. It runs for every PR targeting `main`, including documentation changes, and for pushes to `main`. It does not also run feature-branch pushes. Superseded runs of the same PR are canceled; each `main` push has its own concurrency group.

All jobs use standard `ubuntu-latest` runners, following GitHub's current stable Ubuntu image. Build/lint jobs have 15-minute timeouts; reporting has five minutes. The .NET SDK comes from `global.json`; Node is pinned to 24.14.0 and action references use full commit SHAs with release comments. The OS image and PowerShell are GitHub-maintained rather than immutable; environment versions are recorded in logs. Revisit an explicit OS-version pin only for a demonstrated compatibility requirement. Caches are disabled initially. Revisit caching when measured restore times justify it; setup-dotnet's package cache requires a separate NuGet lockfile policy.

Build/lint permissions are explicitly `contents: read`; only the artifact-reading report job also has `actions: read`. Checkout does not persist credentials, and no repository secrets or write permissions are needed. Fork PRs may require a maintainer to approve the run. A test, lint or reporting failure fails its check; there are no path-based skips or `continue-on-error` exceptions on the build/lint jobs.

### Test reports

The .NET job runs the solution through the existing xUnit/Microsoft.Testing.Platform runner and its bundled TRX reporter. It removes the expected old report before testing and uploads `test-results` with seven-day retention, including after failed tests. The native `--minimum-expected-tests 1` option rejects a run that executes no tests. The workflow skips upload if the run is canceled or the entire test step is skipped.

After the test command succeeds, `ci-dotnet` requires exactly one `Passed` result for `Crucible.Core.Tests.GoldenPathTests.CreatesAndRunsGeneratedApi` in the fresh TRX. A missing, skipped or duplicate result fails this check even if other tests passed. Unrelated platform-specific skips are allowed. The generated suite runs inside this scenario and its individual cases appear in the scenario output. Keep the workflow assertion in sync if the scenario is renamed.

The dependent `ci-report` job uses [dorny/test-reporter](https://github.com/dorny/test-reporter/tree/v3.3.1), pinned to the v3.3.1 commit, to read `Crucible.Core.Tests.trx` from that run's artifact. Open the workflow run's **Summary** page to read the expanded **xUnit Tests** report, including totals, duration, individual test outcomes and failure messages/stack traces. The action rejects missing or unparseable reports and fails when tests failed. Its `fail-on-empty` setting covers missing report files; the native test runner enforces the minimum test count.

`use-actions-summary: true` uses the action's existing Markdown summary renderer without creating API Check Runs. It works with read-only fork PR tokens and does not require `checks: write`, another workflow, a checkout in the reporting job or a custom TRX parser. The `ci-report` job runs after build success or failure, so failed tests can still produce a readable report. If an earlier build step prevents testing/artifact creation, reporting fails with the missing-results diagnostic.

For a local report, first remove any previous `artifacts/test-results/Crucible.Core.Tests.trx`, then run:

```sh
dotnet test --solution Crucible.slnx --configuration Release --no-build --results-directory "$PWD/artifacts/test-results" --report-xunit-trx --report-xunit-trx-filename Crucible.Core.Tests.trx --minimum-expected-tests 1
```

The test command owns the pass/fail result independently of rendering or upload. Do not use VSTest's `--logger trx` with this runner. There is one test project today; use distinct report paths when adding modules.

Verify the visible Summary report against the test logs, including a failing run. Confirm the golden path passed on the expected revision and inspect the raw `test-results` artifact for the generated test outcomes. A local pass does not verify hosted execution, artifact delivery or presentation. If solution execution fails, diagnose it directly and record any direct-assembly fallback separately.

### Merge protection

Workflow files do not enable required checks. With explicit authorization, configure `main` protection using the check contexts actually produced by GitHub Actions: `ci-dotnet`, `ci-lint` and `ci-report`. Proposed policy requires PRs, current branches and all three checks, applies to administrators, and disallows force pushes/deletion without adding an approval-count requirement. Preserve any existing policy when applying this change.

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
| Report on missing or malformed TRX input | The reporting action exits nonzero. |
| Select no matching tests with `--minimum-expected-tests 1` | The native test command exits nonzero. |

Use real YAML files for failure probes. The pinned Prettier version can print a parse error yet exit successfully for malformed YAML supplied through stdin with `--check`; the repository commands check files and were verified to return nonzero. No invalid fixtures should remain in the normal lint inputs.
