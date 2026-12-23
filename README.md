# Crucible

Crucible is a local-first internal developer platform in early development. Use its CLI to initialize a workspace, discover the built-in ASP.NET Core API template, create a service and validate its manifest. The generated API builds, tests and runs directly with .NET. Crucible can preview a fresh local Docker deployment for one named API. Apply and teardown are further steps in [M2](ROADMAP.md#milestones).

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

Use Git and .NET SDK `10.0.116`, pinned in [global.json](global.json). Both the repository and the generated solution need NuGet.org access or a populated package cache for restore. The walkthrough uses curl and an available loopback port.

From the root of a fresh checkout, confirm the SDK version and build Crucible in Release mode.

```sh
dotnet --version
dotnet restore Crucible.slnx -p:Configuration=Release
dotnet build Crucible.slnx --configuration Release --no-restore
```

### Create and validate a service

Create an empty directory outside the checkout. In a POSIX shell, run `workspace="$(mktemp -d)"`. In PowerShell 7 on Windows, run `$workspace = (New-Item -ItemType Directory -Path "$env:TEMP/crucible-$(New-Guid)").FullName`. Stay in the same terminal at the repository root.

```sh
dotnet run --project src/Crucible.Cli --configuration Release --no-build -- init "$workspace"
dotnet run --project src/Crucible.Cli --configuration Release --no-build -- template list
dotnet run --project src/Crucible.Cli --configuration Release --no-build -- service create catalog-api --template aspnet-api --workspace "$workspace"
dotnet run --project src/Crucible.Cli --configuration Release --no-build -- validate --workspace "$workspace"
```

- `init` prints the workspace path and creates only `crucible.json`. Running it again preserves the manifest and reports a conflict.
- `template list` shows `aspnet-api`, its required name and its optional path. Discovery also works outside a workspace.
- `service create` writes the API, tests and README under `services/catalog-api` and registers the service in the manifest. It leaves restore and build to you.
- `validate` reports one service without modifying the workspace. Omit `--workspace` to validate the current directory.

### Build, test and run the generated API

Change to the generated service directory so the .NET CLI uses its SDK and test settings. Check that all six greeting tests pass before starting the API.

```sh
cd "$workspace/services/catalog-api"
dotnet --version
dotnet restore Service_catalog_api.slnx -p:Configuration=Release
dotnet format Service_catalog_api.slnx --verify-no-changes --no-restore
dotnet build Service_catalog_api.slnx --configuration Release --no-restore
dotnet test --solution Service_catalog_api.slnx --configuration Release --no-build --minimum-expected-tests 6
dotnet run --project src/Service_catalog_api.Api --configuration Release --no-build -- --urls http://127.0.0.1:5080
```

If port 5080 is busy, choose another available loopback port in both the run command and the requests below. Once the API reports that it is listening, open a second terminal.

```sh
curl -i --max-time 5 "http://127.0.0.1:5080/greet?name=Ada"
curl -i --max-time 5 "http://127.0.0.1:5080/greet"
```

The first request returns HTTP 200 with `{"message":"Hello, Ada!"}`. The missing name in the second request returns HTTP 400 with `{"error":"name must contain 1-80 characters"}`. Press Ctrl+C in the first terminal to stop the API.

### Preview a local Docker deployment

From the repository root after creating the API, run:

```sh
dotnet run --project src/Crucible.Cli --configuration Release --no-build -- preview catalog-api --workspace "$workspace"
```

Use the [local Automation setup](docs/local-automation.md) to install Pulumi and the Docker plugin. Preview shows the planned image and container, the selected local engine and the intent to publish container port 8080 to a Docker-assigned port on IPv4 loopback. The build and binding are deferred until deployment. Preview cannot confirm a successful build or a reachable API.

## Quality checks

From the repository root after the Release build, run `dotnet test --solution Crucible.slnx --configuration Release --no-build`. The xUnit v3 suite uses Microsoft.Testing.Platform and includes the full walkthrough in an isolated workspace with an automatically assigned loopback port.

If the environment blocks the solution runner's inter-process communication, use `dotnet tests/Crucible.Core.Tests/bin/Release/net10.0/Crucible.Core.Tests.dll` for diagnosis. Record the blocked solution command separately.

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
| `src/Crucible.Infrastructure` | [Isolated local Pulumi Automation](docs/local-automation.md) and Docker target verification |
| `tests/Crucible.Core.Tests` | Core, CLI process and end-to-end API tests |

The CLI composes the local Docker preview with Core. Core owns service selection and application logic independent of the CLI and providers.

The exact SDK pin keeps developer and CI toolchains aligned. `Directory.Packages.props` centralizes package versions, and `Directory.Build.props` shares target framework and compiler defaults.
