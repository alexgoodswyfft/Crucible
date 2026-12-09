# Formatting and quality checks

Run checks from the repository root with the SDK pinned in [global.json](../global.json) and Node.js 22 or newer. Node 24.14.0 and npm 11.11.1 were used for initial verification. Node is needed for documentation checks, not for running Crucible.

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

Every command must succeed. In automation, stop on a nonzero exit code. A successful formatter check does not replace a Release build: some analyzer diagnostics have no automatic code fix. These are local gates; CRU-11 wires them into CI and verifies merge protection.

`NuGet.Config` clears inherited package sources and selects nuget.org, where all current dependencies are published. This makes restore independent of personal feeds and avoids NU1507 with central package management. Review source configuration when a private dependency is actually needed; do not suppress the warning or disable auditing to pass a gate.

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
| `npm run lint` | Both documentation checks, stopping if either fails. |
| `npm run format:yaml` | Formats matching YAML files in place; review the diff. |

The quoted globs are expanded by the tools, so checks behave consistently in PowerShell and POSIX shells. Generated outputs and `node_modules` are excluded. There are currently no maintained YAML files; an empty YAML match succeeds so the same command can be used before and after workflows are added.

Markdownlint uses its default rules except MD013 (line length). Prose is soft-wrapped, and tables and command examples may have long lines; disabling that rule avoids unrelated mass reflow. Other violations remain failures. Markdown hard line breaks may use two trailing spaces. Fix specific Markdown files manually or run `npm run lint:markdown -- --fix` and review all resulting changes.

YAML checking does not detect duplicate mapping keys or validate schemas, GitHub Actions expressions, action versions or workflow behavior. Evaluate actionlint or other domain validation in CRU-11 when actual workflows exist. Prettier was selected over a Python/yamllint toolchain or an ESLint plugin stack because it provides the needed syntax/format check with one additional development tool. Markdownlint provides structural rules that a formatter alone would not enforce. Exact versions and the lockfile avoid downloading a floating tool version during checks.

## Severity and exceptions

| Gate | Policy |
| --- | --- |
| .NET development build | Workleap warning-level diagnostics are reported as warnings; error-level diagnostics still fail. |
| .NET Release build | Compiler/analyzer and MSBuild warnings are errors under Workleap's defaults. |
| .NET CI build | Workleap promotes compiler/analyzer warnings to errors when CI is detected; use Release for the complete gate. |
| NuGet audit | Workleap audits direct/transitive packages, including low-severity advisories; audit warnings fail Release/CI. |
| C# format check | Any required formatting/code-fix change at the default warning/error severity fails verification. |
| Markdown/YAML checks | Any enabled Markdown rule, YAML parse error or formatting mismatch fails; no warning-only bypass. |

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

Use real YAML files for failure probes. The pinned Prettier version can print a parse error yet exit successfully for malformed YAML supplied through stdin with `--check`; the repository commands check files and were verified to return nonzero. No invalid fixtures should remain in the normal lint inputs.
