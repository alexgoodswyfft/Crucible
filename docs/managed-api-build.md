# Managed API build context

CRU-36 implements the CRU-43 managed recipe in
[Crucible.Infrastructure](../src/Crucible.Infrastructure). An infrastructure
caller stages a single registered API with
`LocalApiBuildContext.StageAsync(workspace, service, cancellationToken)`.
The result owns the temporary directory. Keep it alive until the consumer
and its child processes finish reading, then dispose it. Staging works
without a Docker daemon. Consumers own their Docker execution and cleanup.
If staging and its cleanup both fail, the error retains both failures
and identifies the temporary directory that needs cleanup.

## Supported inputs

The context contains a rendered v1 Dockerfile, the resolved project's
`.csproj` and C# sources, and the service-root `.editorconfig`,
`global.json`, `Directory.Build.props`, `Directory.Packages.props` and
`NuGet.Config`. The files retain their service-relative paths. Both default
and custom manifest paths work. The context omits sibling services, tests,
the solution, caller Dockerfiles and ignore files, local environment files,
credentials stored outside the selected inputs, hidden entries and generated
files under `bin` and `obj`.

Use trusted source and keep the checkout stable throughout staging. The
file checks reject symbolic links, reparse points, multiply linked files and
nonregular build inputs. On Linux the host needs the `statx` file status API
to distinguish ordinary files from special files before opening. Selection
by path cannot identify sensitive content inside a C# source or project
file. The build runs MSBuild and package code from the selected project.

The v1 recipe supports editing and adding C# source within the scaffolded
API project, including ordinary subdirectories. It assumes the generated
single-project layout, assembly name, public NuGet.org configuration,
exact SDK settings and standard ASP.NET Core listener. Private feeds,
external project references, custom imports, additional non-C# content and
an overridden assembly name or listener require an explicit packaging
change. Preserve the standard generated settings when using this recipe.

## Toolchain and runtime

| Use | Pinned image |
| --- | --- |
| Download and check the SDK archive | `docker.io/library/buildpack-deps:noble-curl@sha256:02a8f5c7f6c0ffcc3241a0eb1680adead4a96b9ddec0917a1b0ec0642333f8c7` |
| SDK execution and published API runtime | `mcr.microsoft.com/dotnet/aspnet:10.0.16-noble@sha256:48d998547a4ababd526e52f9d11420393ca8671648025978813ec7f46feae8b4` |

The recipe requires BuildKit to supply the automatic `TARGETARCH` build
argument. [Dockerfile platform arguments](https://docs.docker.com/reference/dockerfile/#automatic-platform-args-in-the-global-scope)

The builder can need Docker Hub and Microsoft Container Registry for the
base images, Microsoft's download service for the SDK archive, and NuGet.org
for Release restore. The recipe supports Linux amd64 and arm64. It selects
the official SDK 10.0.116 archive for the target architecture, compares the
archive with the pinned SHA-512 before extraction and confirms the SDK
selection from the staged service directory. [Microsoft .NET release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json)

The final stage copies the Release publish output and runs the API as
`app` on container port 8080. A local caller controls the host binding.
Update and verify the pins when security patches, the scaffold SDK or
supported architectures change. Revisit input selection when a supported
template needs files beyond this context.
