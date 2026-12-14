# CRU-30: Built-in API template and generation boundary

Status: **proposed**, December 11, 2026. Decision owner: Alex (maintainer). This review attachment supports the authoritative YouTrack ADR CRU-30. It and CRU-29 remain Submitted; both PRs must remain unmerged pending joint review and explicit acceptance. Follow the [ADR lifecycle](../adr.md). No product implementation or acceptance is claimed here.

## Context

M1 needs one discoverable template that actually produces a runnable, tested ASP.NET Core API. CRU-25 owns catalog discovery, CRU-26 owns generation/registration safety and buildability, CRU-27 owns generated behavioral tests, and CRU-28 owns the real CLI-to-HTTP scenario and hosted verification. CRU-20/22 supply the milestone context. CRU-18 is Fixed with M0 exit evidence; accepted CRU-19 fixes xUnit v3/Microsoft.Testing.Platform. Open delivery tasks are not prerequisites to this proposal research.

Coordinate with the [CRU-29 proposal at corrected revision c2a87c9](https://github.com/alexgoodswyfft/Crucible/blob/c2a87c922c7c223a937d2a1ab2843930d82cea0a/docs/proposals/cru-29-workspace-contract.md) and [draft PR #13](https://github.com/alexgoodswyfft/Crucible/pull/13). Its workspace/name/path/manifest/CLI and registration rules are proposed constraints for this paired decision, not an already accepted contract. This proposal fills its deliberately open template/catalog/output details without adding public inputs or manifest fields. If either changes during review, reconcile both before acceptance or dependent implementation.

Drivers are a real shared catalog/source, bounded generation with no hidden restore/process/global installation, safe substitutions across valid service identities, standalone reproducible developer commands, and truthful failure/cancellation handling. Preserve CLI parsing/presentation/exits and reusable Core orchestration; add no empty template/provider project or deployment SDK dependency. Exclude Docker/cloud/provisioning, remote catalogs, additional service kinds, package installation during generation, service hardening and distribution packaging.

## Alternatives

| Mechanism | Benefits | Costs and evidence relevant to one template |
| --- | --- | --- |
| Repository-owned embedded assets with bounded direct rendering | Fixed inputs/resources, no generator subprocess or template hive; no new production package. Easy to stage output under Core's existing orchestration. | Crucible owns token escaping, destination inventory, resource packaging and regression verification. Recommended if the small asset set remains maintainable. |
| Same repository-owned source as an SDK custom template | Mature source/file-name substitution and established authoring conventions; viable for richer template families. | Needs SDK invocation, isolated hive/home installation, first-run/update controls, exit/output/cancellation handling and post-action policy. Does not remove Crucible's registration/cleanup responsibility. The disposable comparison uses the same API assets, not the unrelated stock webapi template. |
| Remote registry/template installation | Can distribute independently versioned templates. | Adds network/trust/version/global-state concerns outside M1; excluded rather than a proposed platform feature. |

[Microsoft's template-author reference](https://learn.microsoft.com/en-us/dotnet/core/tools/templates) describes custom template structure and substitution. [The `dotnet new` reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-new) documents update behavior. These are feasible alternatives, not evidence that SDK tooling is unusable. The recommendation is based on this bounded slice and the observed integration work; no performance or long-term maintenance benchmark was collected.

## Rationale

Recommend built-in template `aspnet-api`, bundled version `1.0.0`, implemented after acceptance as trusted embedded resources in the existing Core project with a small deterministic renderer. Discovery and creation resolve the same descriptor/resource set. No template-engine package, subprocess, global installation, new production dependency or new project is needed.

### Catalog, inputs and versioning

The catalog has exactly one entry with this fixture:

```json
{
  "id": "aspnet-api",
  "version": "1.0.0",
  "kind": "api",
  "description": "Minimal ASP.NET Core API with greeting validation and xUnit v3/MTP tests.",
  "requiredInputs": ["name"],
  "optionalInputs": {
    "path": "services/<name>"
  }
}
```

The proposed `crucible template list` stdout is the following two tab-separated lines with LF/final newline; stderr is empty and exit is 0. It does not require or inspect a workspace and makes no network call or output directory:

```text
ID\tVERSION\tKIND\tREQUIRED INPUTS\tOPTIONAL INPUTS\tDESCRIPTION
aspnet-api\t1.0.0\tapi\tname\tpath (default: services/<name>)\tMinimal ASP.NET Core API with greeting validation and xUnit v3/MTP tests.
```

Here the displayed `\t` separators stand for literal tab bytes. Column contents are stable for this template version; clients should use catalog data in Core rather than parse the human CLI table. Missing embedded resources are a failed build/package verification obligation, never a second placeholder catalog. CRU-25 must prove the descriptor resolves the actual generation resources before acceptance; CRU-26 supplies the real creation path.

Only CRU-29's existing public inputs are used:

```text
crucible service create catalog-api --template aspnet-api --workspace ./demo
crucible service create catalog-api --template aspnet-api --path apps/catalog --workspace ./demo
```

Use the exact, case-sensitive ID. Unknown IDs return CRU-29's `CRU-TEMPLATE`/exit 1 with no mutation. There is no template-detail command, registry, template version selector, namespace, framework, package-version or endpoint option. CLI supplies the required service name and optional destination through the proposed D1 grammar; workspace selection/path policy belongs to CRU-29. Kind is always `api`.

The installed Crucible release selects one exact bundled version; template version is distinct from the manifest schema version and generated application's version. Any change to generated bytes/dependencies requires a catalog-version change and re-verification: patches correct defects, minor/major changes require review of capabilities/compatibility. An SDK/repository package upgrade does not silently change already generated projects or the bundled template. Record template ID/version in generated README provenance, not in `crucible.json`; the manifest remains exactly name/kind/path under schema version 1. There is no regeneration/update command in M1.

### Packaging, substitutions and ownership

After acceptance, keep the assets under a versioned resource location in Core, for example `src/Crucible.Core/Templates/AspNetApi/v1/`. Store text assets as non-compilable `.tmpl` resources, explicitly embedded with stable logical names. A fixed descriptor enumerates every resource and output path. The renderer consumes that descriptor; discovery uses the same ID/version/metadata. Loading must work from the built assembly without the source checkout or current directory. CRU-25/26 verification must inspect actual packaged resources, not just source file presence.

Core owns catalog lookup, validated application inputs, bounded resource rendering and reusable filesystem orchestration. CLI owns parsing/rendering/exits and never passes parser objects into Core. Generated ASP.NET dependencies belong only to the generated projects. Keep the current CLI-to-Core direction; introduce a narrow testable I/O boundary only if CRU-26's failure tests demonstrate a need, not an empty future-provider abstraction.

Derive `stem = "Service_" + name.Replace('-', '_')` from the D1-validated service identity. Use `<stem>.Api` and `<stem>.Api.Tests` for project/assembly identifiers and `Crucible.Generated.<stem>` plus `.Tests` for source namespaces. Explicitly set each project's `RootNamespace` to its source namespace rather than relying on the differing project-name default. This is injective over lowercase D1 names because their grammar excludes underscores; preserve repeated hyphens as repeated underscores. The safe prefix handles C# keywords without a new input. Examples:

| Service identity | Stem |
| --- | --- |
| `catalog-api` | `Service_catalog_api` |
| `a-b` | `Service_a_b` |
| `ab` | `Service_ab` |
| `a--b` | `Service_a__b` |
| `class` | `Service_class` |

Do not PascalCase, collapse separators, derive identifiers from the destination directory, or place raw hyphenated names into C# namespaces. A custom path changes location only. Project references and generated README commands must use the same derived identifiers. Rendering substitutes only the validated original service name and safe stem into explicitly enumerated token sites in trusted assets. Workspace/destination strings are not interpolated into source/configuration text. No arbitrary expressions, shell execution, user templates, recursive expansion or remote includes are allowed. Reject unknown/unresolved tokens, output collisions or resource defects before publishing output. Validate the fixed rendered relative output paths again; write UTF-8 without BOM, LF/final newline, using create-new semantics into owned staging.

### Generated layout and development policy

For `catalog-api`, the service directory contains only these source/configuration files at generation time; no `bin`, `obj`, restore cache, certificate, launch profile or workspace manifest is generated inside it:

```text
Service_catalog_api.slnx
README.md
.editorconfig
.gitattributes
global.json
Directory.Build.props
Directory.Packages.props
NuGet.Config
src/Service_catalog_api.Api/Service_catalog_api.Api.csproj
src/Service_catalog_api.Api/Program.cs
src/Service_catalog_api.Api/Greeting.cs
tests/Service_catalog_api.Api.Tests/Service_catalog_api.Api.Tests.csproj
tests/Service_catalog_api.Api.Tests/GreetingTests.cs
```

The solution lists both projects; the test project references the application using a relative path. Its executable test runner sets `UseMicrosoftTestingPlatformRunner=true`. The application uses `Microsoft.NET.Sdk.Web`; both target `net10.0`, nullable enabled and implicit usings enabled, with no explicit language-version override. Root `.editorconfig` sets `root=true`, UTF-8/LF/final newline and the normal whitespace policy; Workleap supplies C# conventions. `.gitattributes` fixes text to LF. Own `Directory.Build.props` and `Directory.Packages.props` prevent accidental inheritance of an enclosing repository's project/central-package settings. This is normal nearest-file MSBuild discovery, not immunity to every explicitly imported/custom machine target.

Generated `global.json` pins SDK `10.0.116`, `rollForward=disable`, `allowPrerelease=false`, and selects `Microsoft.Testing.Platform` as the solution test runner. No SDK installation is performed. This SDK includes the ASP.NET/.NET runtime needed for local execution. Explicit generated central package pins are:

| Package | Version | Scope |
| --- | --- | --- |
| `Workleap.DotNet.CodingStandards` | `2.0.9` | Privately applied to both generated projects; development/analyzer tooling. |
| `xunit.v3.mtp-v2` | `4.0.0` | Generated executable tests, preserving accepted CRU-19. |
| `Microsoft.Testing.Platform` | `2.4.0` | Generated tests, preserving accepted CRU-19. |

Shared generated props preserve Workleap's Release/CI warning-as-error and auditing policy. Do not suppress diagnostics/audit failures to make the template pass. No MVC test-host package, test adapter, application NuGet package, OpenAPI/Swagger or deployment package is needed for the proposed typed handler plus real-process verification. Generated `NuGet.Config` clears inherited sources and selects only `https://api.nuget.org/v3/index.json`. Restore therefore needs network or an appropriate existing cache; exact direct pins do not claim a locked transitive graph or fully offline/hermetic builds. Template updates must separately review SDK/packages/audit compatibility and bump the bundled version.

Generation itself only requires a runnable Crucible and writable, valid workspace. It does not invoke `dotnet`, probe/install the generated SDK, restore packages, build or run code. A developer explicitly performs those later steps with the pinned SDK; missing SDK/restore access is reported by those commands, not hidden behind generation side effects. Broken/missing bundled resources fail creation without registration; permissions/conflicts follow D1 diagnostics.

### API behavior, tests and run commands

The generated API maps `GET /greet` with optional query string `name` to the same typed handler exercised by tests. A nonblank value of at most 80 UTF-16 code units returns 200 JSON `{"message":"Hello, <name>!"}`. Preserve the supplied name; do not trim it. Missing, empty, whitespace-only or longer input returns 400 JSON `{"error":"name must contain 1-80 characters"}`. The visible error says characters, but the precise bound uses .NET `string.Length`; no Unicode grapheme-count promise is made. Responses are UTF-8 JSON using ASP.NET's standard JSON serialization. Unknown routes use framework 404 behavior.

Generated behavioral tests call the real typed endpoint handler and assert status/value, with six discovered cases: named caller success, null/empty/blank inputs, exactly-80 acceptance, and 81 rejection. They prove application response/validation behavior, not HTTP route binding, middleware, serialization or TCP startup. CRU-27 must deliberately break a promised response in disposable generated output, observe the relevant failing test/nonzero command, regenerate/restore the source and observe green. CRU-28 must run the real local process and verify both the success JSON/status and a missing-name 400, independently of those handler tests.

Generated README provenance names `aspnet-api`/`1.0.0`, source layout and prerequisites. From the generated service directory, its exact developer command examples are:

```sh
dotnet --version
dotnet restore Service_catalog_api.slnx -p:Configuration=Release
dotnet format Service_catalog_api.slnx --verify-no-changes --no-restore
dotnet build Service_catalog_api.slnx --configuration Release --no-restore
dotnet test --solution Service_catalog_api.slnx --configuration Release --no-build --minimum-expected-tests 6
dotnet run --project src/Service_catalog_api.Api --configuration Release --no-build -- --urls http://127.0.0.1:5080
```

`GET http://127.0.0.1:5080/greet?name=Ada` must return 200 and `{"message":"Hello, Ada!"}`; `/greet` must return the documented 400. The fixed port is a developer example: choose a different available loopback port if occupied, and stop the foreground app with Ctrl+C. Automated verification owns a dynamically assigned loopback port, bounded startup/request/exit timeouts, captured logs and exact child-process handles; it must not kill an unrelated process or delete a port owner's files. HTTP is local only; production TLS/authentication/authorization, observability and deployment hardening are outside this template's promise. No launch-settings HTTPS profile or development-certificate operation is part of generation.

### Coordination with CRU-29 and ordinary failure protocol

| Boundary | Joint proposed contract |
| --- | --- |
| CLI/input policy | Use D1's four leaves, exact ID/name/path/workspace inputs, help/parse mapping and domain exits unchanged. No extra user inputs. |
| Persistence | D1 `crucible.json` schema 1; append `{name,kind:"api",path}`. No template provenance field or additional service manifest. |
| Names/paths/links | D1 validates original identity and relative destination, rejects conflicts/overlap/case mismatch/links, and selects the workspace. D2 derives safe source identifiers independently of destination. |
| Candidate preflight | Before rendering or temporary-manifest writes, D1 checks the complete appended candidate in its exact normalized UTF-8 representation against declaration/schema/depth rules and the inclusive 1,048,576-byte reader limit. Overflow from normalization or append returns `CRU-SCHEMA`/exit 1, preserving original bytes and creating no staging, final output or temporary manifest. |
| Rendering | D2 resolves the same embedded catalog resources and renders all output into uniquely owned same-filesystem staging. No restore/network/process/global installation. |
| Registration | D1 Core orchestration writes the already validated candidate bytes to a full temporary manifest beside the original, rechecks original bytes/paths, publishes complete output without overwrite, then replaces the manifest last. |
| Failure/readback | Original manifest confirmed: clean only owned staging/final files, temporary manifest and newly created empty parents. Candidate confirmed: committed success, retain final output. Neither/unreadable: indeterminate failure, retain/report owned paths; no destructive retry or claimed rollback. |
| Cleanup | After confirmed commit/rollback, remove remaining owned temporary manifest/staging; report retained owned paths. Cleanup warning after commit does not undo success. Never recursively remove a pre-existing parent. |
| Cancellation | Before confirmed registration: observed cancellation uses exit 130 with owned rollback/retained-path reporting. Candidate-confirmed registration uses success 0 even if cancellation arrives late. Indeterminate I/O outcome uses 1. |

This adopts the complete D1 readback/cleanup policy, including its exceptions to byte-preservation claims. For init/validation/preflight and confirmed rollback, preserve existing bytes as specified. A complete published directory without a registered manifest entry is a reported remainder, not a successfully created service; a retry must reject occupied output until inspected. Rechecks reduce accidental edits but do not provide atomic compare-and-swap, multi-writer or hostile-filesystem safety. A process crash/power failure may leave staging or unregistered output; there is no M1 startup recovery or multi-file/crash-durability guarantee.

The template choices require no additional CRU-29 inputs or manifest fields. This shared table incorporates the joint-review correction requiring complete-candidate bounds validation before mutation. CRU-26 must cover exact-limit/over-limit candidates, normalization-only expansion and append expansion, with original-byte preservation and no output on rejection. Joint review must confirm the shared table against both actual PR revisions, including ID, kind, default/custom paths, stem transformation, exact package policy, output inventory and commit/cancellation order. If either proposal changes materially, revise the affected proposal/delivery descriptions before implementation; do not silently expand CRU-25/26/27 into a larger task.

## Consequences

The recommendation avoids a template-engine runtime dependency and its subprocess/global-state boundary for one fixed asset set, while making Crucible responsible for rendering and packaging correctness. Embedded assets must remain discoverable after build/publish, and every release needs generated output verification. The naming transform is portable and collision-free over D1 names, though less idiomatic than a human-chosen PascalCase project name.

Generated local props/pins reduce parent-policy surprises and make prerequisites visible, but do not freeze every transitive dependency, machine MSBuild customization or runtime environment. Workleap makes source generation fail visibly when conventions/audits are wrong; source fixes or reviewed upgrades are required. Typed handler tests are small and fast, with a clear limit: actual HTTP and public-CLI lifecycle still require CRU-28 evidence. No production-ready API, security posture, container image or deployment is promised.

Ordinary failure consistency keeps incomplete output out of the manifest, but cleanup can fail and crash/concurrent-edit recovery is manual. Developers own generated source after creation; there is no automatic template upgrade. Supporting another family, user parameters, network sources or linked workspaces would require new evidence and the existing decision process.

## Learning

Evaluation date: December 11, 2026, source `2d90521`, SDK 10.0.116, Windows. Disposable comparison source/output/logs are retained only under ignored `artifacts/cru30-template-experiment`. They are proposal evidence, not maintained product templates or delivery acceptance. The same API/config/test assets are used for direct rendering and an SDK custom template so differences are in generation mechanics.

The same 13 final source/configuration files matched SHA-256 values before explicit restore, with no `bin`, `obj`, template config or restore output in fresh SDK output. The custom SDK template has no restore/post-actions. Direct generation is a fixed inventory copy/substitution experiment; it is not the future production Core renderer or embedded-resource implementation.

| Experiment and command | Observed outcome | Scope/limit |
| --- | --- | --- |
| Direct and SDK-generated solutions: `dotnet restore Service_catalog_api.slnx -p:Configuration=Release`, `dotnet format Service_catalog_api.slnx --verify-no-changes --no-restore`, `dotnet build Service_catalog_api.slnx --configuration Release --no-restore`, `dotnet test --solution Service_catalog_api.slnx --configuration Release --no-build --minimum-expected-tests 6` | All final commands exited 0; Release builds zero warnings/errors and tests 6/6, zero skipped. Both outputs include private Workleap 2.0.9 and central CRU-19 pins. | Built nested under the repository with their own props/configuration. Preliminary output lacked Workleap; final observations use the complete policy. |
| SDK custom-template install/create from the same assets | `dotnet new install <assets> --debug:custom-hive <owned-hive>`, then `dotnet new cru30-probe-api --name Service_catalog_api --ServiceName catalog-api --output <owned-output> --debug:custom-hive <owned-hive> --no-update-check` both exited 0. | Dedicated CLI home/hive, telemetry opt-out and explicit certificate-generation false flag on later calls. The custom-hive switch is a debug integration mechanism, not a stable public application API. No global template installation was requested. |
| Deliberate behavioral regression in direct disposable output | Changed handler `Hello, {name}!` to `Broken, {name}!`; Release build passed, test command exited 2 with `GreetsNamedCaller` failing: 1 failed/5 passed. Restored original bytes, reran format/build/tests, all exited 0 and tests 6/6. | Demonstrates a real assertion catches changed promised behavior, not merely assembly loading. No broken maintained fixture remains. |
| Real owned API processes, one per mechanism | Started `dotnet <app-dll> --urls http://127.0.0.1:0`; discovered assigned address with 20-second startup bound and 5-second request bounds. Ada returned exact 200 JSON; missing, blank and 81-unit names returned exact 400 JSON for each mechanism, eight observations. Both processes stopped in finally. | Observes local route/binding/serialization/TCP. No public Crucible CLI or hosted generator scenario is exercised. An initial log-read sharing error was fixed in the probe; final eight-case run passed. |
| Direct substitutions for `a`, `class`, `a--b` | Generated `Service_a`, `Service_class`, `Service_a__b`; both projects restored/Release-built with zero warnings/errors. | Verifies representative identifier/reference compilation. Injectivity over the specified grammar follows from preserving hyphens as underscores, not from exhaustive builds. |
| Parent neutral-copy check: `pwsh -NoProfile -File artifacts/cru30-neutral.ps1` | Copied only the 13 hash-listed files to an owned temporary directory outside the checkout; restore/verify-format/Release-build/test commands above all exited 0, tests 6/6, zero build warnings/errors. Removed only the validated owned directory afterward. | Separate parent-run evidence that source does not rely on repository ancestry. It is not package/publish extraction evidence. |

The standards-enabled comparison initially exposed IDE0130 because the generated test namespace differed from the project-name default. Explicit test `RootNamespace` and source formatting fixed it without suppression; the final common source includes those fixes. Six test cases are `GreetsNamedCaller`, `RejectsMissingOrBlankName(null/empty/blank)`, `AcceptsMaximumLengthName` and `RejectsOverlongName`. They exercise the typed handler; the separate HTTP observations cover the pipeline.

The first isolated-home SDK call initially omitted `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` and printed first-run HTTPS-certificate installation text despite `DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1`. Subsequent public certificate metadata inspection found only an existing March 9, 2026 certificate, none dated that day; no certificate was removed or modified by the experiment. Without a pre-run baseline, this is not complete pre/post global-state proof. Further calls explicitly disabled certificate generation, used owned home/hive and disabled update checks. Ordinary NuGet cache writes occurred during explicit restore. The incident demonstrates why SDK first-run controls need evaluation; it does not prove a new certificate was created or rule out SDK templating.

Exact scripts, source inventories, hashes, stdout/stderr and limits are retained in the ignored comparison report and logs; parent inspected them. The [upstream ASP.NET template test guidance](https://github.com/dotnet/aspnetcore/blob/main/src/ProjectTemplates/README.md) provides context for custom-hive experiments. No performance comparison was made. No production embedded catalog/renderer, actual CLI creation, injected registration/cancellation/cleanup failure, crash recovery, Linux generator run or hosted generated-output workflow was exercised; CRU-25 through CRU-28 retain those obligations after acceptance. Repository smoke tests are separate evidence.

Learning: equal generated output does not imply equal integration cost. Direct assets remove the generator subprocess/hive boundary while retaining packaging/substitution duties; SDK tooling remains a viable future alternative. Deterministic safe identifiers and standalone settings are part of the template contract. Handler red/green, real local HTTP, neutral-directory builds and eventual CLI/hosted lifecycle checks establish different claims and must remain distinct.

## Revisit Criteria

Revisit before a second template family, an external source or regeneration/update feature; when bounded substitutions become a language/framework; if resource packaging/name substitution defects recur; when supported SDK/package/audit compatibility changes; if measured maintenance makes SDK tooling simpler; or before expanding input/path/filesystem/recovery guarantees. Require fresh same-output comparison rather than an assumed performance advantage.

Proposed actions: update this existing CRU-30 ADR with the reviewed six-section recommendation/evidence, retain ADR/Submitted and existing links, publish a scoped draft PR and cross-reference CRU-29/PR #13. No new issue/link, state acceptance, merge or product dependency change is included. CRU-25/26/27 already depend on CRU-30; their implementation/verification remains separate after joint decision acceptance. Both PRs stay unmerged and both ADRs pending joint maintainer review until an explicit authorized outcome records reviewer/date and the agreed contracts.
