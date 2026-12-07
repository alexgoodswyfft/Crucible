# Crucible

A local-first, CLI-driven internal developer platform and platform engineering learning project. See [the project overview](crucible-plan.md) and [roadmap](ROADMAP.md).

## Getting started

Install the .NET SDK version specified in `global.json` (10.0.115). From the repository root:

```sh
dotnet restore Crucible.slnx
dotnet build Crucible.slnx --no-restore
dotnet test --solution Crucible.slnx --no-build
```

The test command uses the native Microsoft.Testing.Platform runner, with xUnit v3. The initial smoke test verifies that the production assembly can be loaded; it does not represent product behavior.

To run this test project directly through MTP after building (without the solution-level runner's inter-process communication):

```sh
dotnet tests/Crucible.Core.Tests/bin/Debug/net10.0/Crucible.Core.Tests.dll
```

Run the placeholder CLI with `dotnet run --project src/Crucible.Cli`.

## Solution layout

| Project | Responsibility |
| --- | --- |
| `src/Crucible.Cli` | CLI entry point and future presentation layer |
| `src/Crucible.Core` | Future application orchestration, independent of CLI UI and infrastructure providers |
| `tests/Crucible.Core.Tests` | Unit tests and initial bootstrap smoke test |

The CLI depends on Core, not the reverse. This keeps application logic reusable from future interfaces without adding speculative service boundaries. Add infrastructure and template projects when their first working vertical slice requires them.

The exact SDK pin makes developer and CI toolchains match; update it deliberately for servicing releases. Central Package Management (`Directory.Packages.props`) keeps package versions consistent across projects, while `Directory.Build.props` shares target framework and compiler defaults. The `.slnx` format is supported by .NET 10 and gives a compact, readable solution file.
