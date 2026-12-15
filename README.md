# Crucible

Crucible is a local-first internal developer platform in early development. It aims to give developers one CLI to scaffold services, provision the infrastructure they need, and manage their lifecycle. The first planned workflow takes an ASP.NET Core API from scaffolding to deployment and teardown on local Docker.

The current repository contains the .NET solution, a CLI with workspace initialization, manifest validation and built-in template discovery, and Core and CLI process tests.

## Project direction

- [Engineering instructions](AGENTS.md) define project boundaries, coding standards and the delivery workflow.
- [Agent workflow contract](docs/agent-workflows.md) defines discovery, authority, evidence and handoff for the planned reusable workflows.
- [Planning skill](.agents/skills/crucible-plan/SKILL.md) refines milestones and CRU tickets; invoke `$crucible-plan` or select it in a supported skill selector. Planning alone does not authorize backlog writes.
- [Ticket implementation skill](.agents/skills/crucible-implement-ticket/SKILL.md) delivers assigned CRU work with scoped checks and evidence; invoke `$crucible-implement-ticket` or select it in a supported skill selector.
- [PR creation skill](.agents/skills/crucible-create-pr/SKILL.md) prepares traceable PRs and publishes drafts when authorized; invoke `$crucible-create-pr` or select it in a supported skill selector.
- [PR review skill](.agents/skills/crucible-review-pr/SKILL.md) assesses a PR against tickets, decisions and standards; invoke `$crucible-review-pr` or select it in a supported skill selector. Reviews are read-only by default.
- [Architecture decision skill](.agents/skills/crucible-adr/SKILL.md) evaluates alternatives and prepares learning-oriented ADR proposals; invoke `$crucible-adr` or select it in a supported skill selector. Recording a decision requires scoped authorization and does not imply maintainer acceptance.
- [Roadmap milestones](ROADMAP.md#milestones) define the capabilities and exit gates from engineering bootstrap through the local MVP and beyond.
- [M0 engineering bootstrap](ROADMAP.md#m0-bootstrap-scope) defines the foundation for delivery.

## Getting started

To work from a checkout, install Git and the .NET SDK pinned in [global.json](global.json). Run these commands from the repository root.

```sh
dotnet restore Crucible.slnx
dotnet build Crucible.slnx --no-restore
dotnet test --solution Crucible.slnx --no-build
```

The solution test command runs the xUnit v3 tests through Microsoft.Testing.Platform.

If the environment blocks the solution runner's inter-process communication, run the test assembly directly after building.

```sh
dotnet tests/Crucible.Core.Tests/bin/Debug/net10.0/Crucible.Core.Tests.dll
```

Initialize an existing empty directory from the checkout:

```sh
mkdir demo
dotnet run --project src/Crucible.Cli -- init ./demo
```

This creates only `demo/crucible.json`. Running `init` again reports a conflict and preserves the existing manifest.

Validate a workspace with
`dotnet run --project src/Crucible.Cli -- validate --workspace ./demo`. Omit
`--workspace` to validate the current directory. Validation reports the service
count or the first diagnostic and leaves the workspace unchanged.

List built-in templates with `dotnet run --project src/Crucible.Cli -- template list`. Use `template list --help` for command help. Catalog discovery also works from a directory without a Crucible workspace.

## Quality checks

Use [the quality guide](docs/quality.md) for the complete Release build/test, C# formatting, Markdown/YAML and GitHub Actions checks. Quality tooling requires Node.js 22 or newer, PowerShell 7 and the committed npm lockfile. Workleap's .NET conventions are applied to all projects; Release builds treat warnings as errors.

The [CI workflow](.github/workflows/ci.yml) defines `ci-dotnet`, `ci-lint` and `ci-report` checks for PRs targeting `main` and pushes to `main`, using standard Ubuntu runners. Read the xUnit report on the workflow run's Summary page; raw TRX artifacts are retained for seven days. Required-check protection is a separate repository setting; the quality guide describes its configuration and verification.

## Delivering a change

1. Read the assigned CRU task and verify its required dependencies and decisions in YouTrack before implementation. Keep the detailed backlog and acceptance evidence there.
2. Implement the scoped change on a task-specific branch, following the [engineering instructions](AGENTS.md), and run every check in the [quality guide](docs/quality.md#install-and-check).
3. Prepare a PR with the CRU key, scope, verification results and remaining risks. Obtain authorization before publication; use the [PR creation skill](.agents/skills/crucible-create-pr/SKILL.md) for target and readback checks.
4. Review the exact PR revision using the [PR review skill](.agents/skills/crucible-review-pr/SKILL.md), and verify its hosted CI results. Confirm merge authorization and review conditions before merging; then record authorized ticket evidence and acceptance.

The [workflow contract](docs/agent-workflows.md#authority-and-approval) defines the separate authorization gates. Local checks, review, hosted CI, merge and ticket acceptance each need their own evidence.

## Solution layout

| Project | Responsibility |
| --- | --- |
| `src/Crucible.Cli` | CLI entry point and presentation |
| `src/Crucible.Core` | Built-in template catalog and application logic independent of CLI UI and infrastructure providers |
| `tests/Crucible.Core.Tests` | Core tests and CLI process tests |

The CLI references Core so future interfaces can reuse application logic. Add infrastructure and template projects when their first working vertical slice requires them.

The exact SDK pin keeps developer and CI toolchains aligned. `Directory.Packages.props` centralizes package versions, and `Directory.Build.props` shares target framework and compiler defaults.
