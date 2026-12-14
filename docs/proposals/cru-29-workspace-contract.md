# CRU-29: Versioned workspace, manifest and M1 CLI contract

Status: **proposed**, December 11, 2026. Decision owner: Alex (maintainer). This is the review attachment for the existing YouTrack ADR CRU-29, which remains authoritative and Submitted. No decision is accepted here. Review this proposal together with CRU-30 before accepting either or merging this PR. Follow the [ADR lifecycle](../adr.md); do not treat merging documentation as implementation evidence.

## Context

M1 must initialize a workspace, discover one API template, create a service and validate its declaration. The current CLI is a placeholder. CRU-23 through CRU-26 need an explicit persisted and command contract before implementation; CRU-20/21/22 provide the milestone context. CRU-18 is Fixed with M0 exit evidence. The only accepted existing ADR, CRU-19, retains xUnit v3/Microsoft.Testing.Platform; this proposal preserves it.

Drivers are a small reviewable contract, actionable diagnostics, portable local paths, preservation of developer files and a usable command surface without a generic framework. CLI owns parsing, help, rendering and exit codes; Core owns reusable validation and orchestration and stays independent of CLI UI and concrete deployment SDKs. No new project/interface is justified by this proposal.

Exclude deployment, Docker/cloud, secrets/provider configuration, external template registries, migrations, automatic restore/build/run commands and extra service kinds. CRU-30 owns the template ID/version/catalog, assets or generation mechanism, generated layout and SDK/package/test/run policy. Its review must agree with the registration protocol below. This proposal evaluates those shared boundaries without choosing CRU-30's implementation.

## Alternatives

| Choice | Benefit | Cost and fit for M1 |
| --- | --- | --- |
| Versioned JSON with platform parsing | No new manifest parser dependency; explicit arrays/types/version; straightforward strict validation. | No comments; authoring mistakes need useful diagnostics. Recommended for the small declarative contract. |
| Versioned YAML | Familiar hand editing and comments. | Adds a parser/package and policy for aliases, scalar typing and duplicate keys; no demonstrated M1 need outweighs this work. Remains viable if real editing evidence favors it. |
| Directory inference alone | Less explicit state to edit. | Cannot fulfill the roadmap's declarative manifest or independently record identity/location. Directory conventions can still provide defaults. |
| Narrow in-repository CLI parser | Four leaf commands could be parsed without a new package. | Crucible would own arity, quoting/token forms, duplicate options, nested help, errors and future maintenance. Feasible, but no demonstrated benefit over the tested library for this grammar. |
| System.CommandLine 3.0.1 in CLI only | Real nested commands, typed options, arity errors and help already exercised against this grammar. | Adds a direct dependency and owns upstream compatibility; defaults still need explicit application policy. Recommended, subject to acceptance and delivery verification. |

The [NuGet package record](https://www.nuget.org/packages/System.CommandLine/3.0.1) was read on December 11, 2026; the isolated experiment restored exactly 3.0.1 on SDK 10.0.116. [Microsoft's syntax guide](https://learn.microsoft.com/en-us/dotnet/standard/commandline/syntax) documents the command model and token forms. This comparison does not select an unpinned future release. After acceptance, CRU-23 must add the exact central package pin privately to CLI as appropriate; Core gets no command-library dependency. No production package change is made in this PR.

## Rationale

Recommend one root `crucible.json`, strict schema version 1, and the four leaf commands below using System.CommandLine 3.0.1. These choices retain ordinary .NET parsing and concentrate custom work on domain validation and safe writes. The following is proposed normative behavior for the delivery tasks, not behavior already available in the placeholder CLI.

### Workspace and representation

The selected workspace is the command's explicit directory, or the invocation's current directory when omitted. Resolve a relative workspace option against the invocation directory exactly once. Do not search parents, infer a repository root, or change process working directory. `crucible.json` directly inside that directory is the only manifest; there is no per-service manifest or hidden state directory in M1.

Initialization requires an existing ordinary, empty directory. Do not create missing parents or accept an occupied directory, even if it contains only hidden files or an existing valid manifest. Repeated initialization fails as a conflict; there is no `--force` or merge mode. On success create only `crucible.json`, using create-new semantics and these UTF-8 bytes without BOM, with LF and final newline:

```json
{
  "schemaVersion": 1,
  "services": []
}
```

The one-service fixture is:

```json
{
  "schemaVersion": 1,
  "services": [
    {
      "name": "catalog-api",
      "kind": "api",
      "path": "services/catalog-api"
    }
  ]
}
```

All fields shown are required; no other fields are allowed at either object level. `schemaVersion` is the literal JSON number `1` (not a string, decimal or exponent form); any other integer version is unsupported. `services` is an array of zero or more entries, each with string `name`, `kind` and `path`. `kind` must be `api`. Its explicit discriminator identifies the supported service intent without conflating it with a template source. Multiple entries of that kind are allowed. Do not persist template provenance/version until a concrete requirement justifies a compatibility decision.

Require strict, well-formed UTF-8 JSON; accept an optional leading UTF-8 BOM on reads, strip it before parsing, and reject malformed byte sequences. Reject comments, trailing commas, duplicate decoded property names, unknown fields, incorrect property casing, nulls and type coercion. Object property order and whitespace are insignificant to validation. Limit input to 1 MiB and nesting depth to 32; reject excess input with an actionable diagnostic before unbounded processing. These are M1 bounds, not a claim of adversarial-input hardening.

Readers accept only version 1. There is no migration or forward-field tolerance. A new optional field still needs an explicit version/compatibility decision because older readers reject it. Validation never rewrites input. Successful service registration writes the entire known schema as two-space-indented UTF-8 without BOM, LF/final newline, field order as above, preserving existing service order and appending the new entry. This intentionally normalizes formatting only on successful mutation. Validation/preflight failures and confirmed precommit rollback preserve the original bytes. An uncertain replacement outcome follows the reconciliation policy below; it cannot promise original-byte preservation.

Before any generation or temporary-manifest write, construct and validate the complete appended candidate using that exact serialized representation. Apply the same JSON/schema, identity/path-declaration and depth rules and the inclusive 1 MiB limit (1,048,576 UTF-8 bytes, including whitespace and final newline) to the candidate, not just the original input. Bound serialization and stop when the limit would be exceeded; do not allocate unbounded output. The new destination need not exist during this declaration check; it must be absent until complete output is published. If normalization or the appended entry exceeds a reader bound, return `CRU-SCHEMA`/exit 1 identifying `crucible.json`, the bound and an action such as choosing another workspace. Preserve original bytes and create no staging, final output or temporary manifest. Never commit a candidate that the reader would reject.

### Identity, path, casing and links

A name is 1-63 ASCII characters: a lowercase letter first, lowercase letters/digits/internal hyphens thereafter, and a letter/digit last. One-letter names are valid. Reject Windows device names `con`, `prn`, `aux`, `nul`, `com1` through `com9` and `lpt1` through `lpt9`. Names are exact lowercase ordinal identities; do not silently lowercase, trim or otherwise repair them. Duplicate names are invalid.

A service path is one or more `/`-separated components with that same portable component grammar and device-name exclusion. It is relative to the selected workspace, with no leading/trailing/repeated slash, backslash, drive/UNC/device prefix, colon, whitespace, dot component, traversal, environment expansion or home expansion. This deliberately excludes otherwise legal platform filenames. Default creation path is `services/<name>`; an explicit `--path` can choose another valid relative path. Reject equal or ancestor/descendant service paths using component boundaries, so `a` and `a/b` conflict but `a` and `ab` do not.

Resolve using the selected absolute workspace and platform path APIs. Verify containment with relative path components, rejecting rooted results or `..` as a component; a raw string prefix is insufficient. Validate actual existing entry spelling against manifest components with ordinal equality on both Windows and Linux, even on a case-insensitive filesystem. A casing mismatch is an error, never an implicit rename. The selected root's spelling follows the OS; the portable lowercase rule applies to manifest service paths, not a user's home directory.

Reject a symbolic link, junction or other detected reparse point in the selected root, any existing ancestor from its filesystem root, the manifest entry itself, and every existing component of a service path. Inspect directory entries without following links, including dangling links. An inaccessible/uninspectable entry fails closed. Do not treat `GetFullPath` as physical link resolution. This conservative policy sacrifices linked workspaces for a simpler local contract. [Path.GetFullPath](https://learn.microsoft.com/en-us/dotnet/api/system.io.path.getfullpath?view=net-10.0) and [FileAttributes](https://learn.microsoft.com/en-us/dotnet/api/system.io.fileattributes?view=net-10.0) describe the platform primitives; [Windows naming rules](https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file) explain reserved names.

For validation, every registered path must exist as an ordinary directory. Do not require a specific project filename or inspect its contents/buildability here; CRU-30 and generation verification own that contract. Unregistered workspace content is allowed after initialization and is not traversed by validation. For creation, the destination must not exist at all, even as an empty directory, file or dangling link. Existing ordinary parent directories are allowed. Windows and Linux are the initial verification targets; other filesystems/platforms need their own evidence.

This is a trusted, single-writer local-workspace model. Hard-link alias detection, hostile concurrent path replacement, network-filesystem guarantees and race-proof sandbox containment are not provided. Before manifest commit, re-read and compare original manifest bytes and recheck affected paths; abort on a detected change. This reduces accidental concurrent-edit risk but is not an atomic compare-and-swap or a multi-writer guarantee.

### Command grammar and help

```text
crucible init [<directory>]
crucible validate [--workspace <directory>]
crucible template list
crucible service create <name> --template <id> [--path <relative-path>] [--workspace <directory>]
crucible --version
crucible [<command> ...] --help
```

Commands and options are case sensitive. Accept native `--option value`, `--option=value` and `--option:value` forms, and shell-quoted values containing spaces. A following token beginning with `--` can be consumed as a string option value; for example `--workspace --help` selects a directory literally named `--help`, rather than requesting help. Put help in an option position, such as `service create --help`. `--` ends option parsing and subsequent tokens obey positional arity. Only `-h` aliases `--help`; no application short-option aliases, abbreviations or implicit aliases. Reject repeated scalar options, missing values, unknown commands/options and surplus arguments before any Core action. Disable response-file expansion and POSIX bundling. Clear built-in directives and reject leading bracket directive tokens before parsing, since clearing directives alone silently consumes them. Environment interpolation is not performed by Crucible (shell expansion is external). Recognized help and version actions take precedence over other parse errors according to the configured library behavior; those actions never execute a mutation. Missing root/group commands without help produce usage failure. CRU-23 must verify this configuration against the pinned package rather than assuming all library defaults match.

`init` chooses its positional directory; it has no `--workspace`. `template list` requires no workspace and performs no network/workspace access. `validate` and `service create` select the workspace explicitly or use current directory. The template ID is an opaque exact catalog ID supplied by CRU-30, not a second service name or persisted path. Unknown IDs are application errors. No template detail command or generation option is added just for future flexibility.

Root help must contain these usage/command/option semantics (spacing and library-generated descriptive formatting are not byte-stable):

```text
Usage: crucible <command> [options]
Commands:
  init [<directory>]       Initialize an existing empty directory
  validate                Validate crucible.json without changing files
  template list           List built-in templates
  service create <name>   Create and register a service
Options:
  -h, --help              Show help
  --version               Show the Crucible version
```

`crucible service create --help` must show:

```text
Usage: crucible service create <name> --template <id> [options]
Arguments: <name>          Lowercase portable service name
Options:
  --template <id>          Required built-in template ID
  --path <relative-path>   Default: services/<name>
  --workspace <directory>  Default: current directory
  -h, --help               Show help
```

All leaf/group help succeeds with exit 0 and output on stdout; `--version` at the root prints the product informational version and exits 0. No ANSI color, progress animation or interactive prompt is required. Human help/catalog column widths and localized runtime exception messages are not stable machine APIs. CRU-30 must supply the exact catalog fixture for `template list`, including the ID used for creation; its values are intentionally not invented here.

### Results and diagnostics

| Exit | Meaning | Output |
| --- | --- | --- |
| 0 | Successful operation, help or version | Success/help/catalog on stdout. |
| 1 | Application failure: invalid manifest/domain value, missing/unreadable path, conflict, I/O/internal failure | Diagnostic on stderr; no success line. |
| 2 | Command grammar/option/arity error | Parser diagnostic and relevant usage on stderr; no Core action. |
| 130 | Cancellation observed before the registration commit point | Cancellation/retained-output diagnostic on stderr. |

CLI maps parser failures to 2 rather than the tested library default 1. Validate names, paths, template lookup and manifests in Core; these are application failures (1), not parser errors (2). No stack trace on expected errors. Unexpected failures also return 1 with a concise internal-error diagnostic; never dump credentials or file contents. Cancellation before mutation changes nothing; cancellation after a confirmed manifest commit reports success (0), since the service is registered.

Domain diagnostics use `error <code>: <location>: <reason>; <action>`. Manifest locations include `crucible.json` and JSONPath-style field/index; syntax errors also include one-based line and column. Parser wording comes from the pinned library, so do not depend on its exact punctuation. Examples of the proposed observable behavior:

```text
$ crucible init ./demo
Initialized workspace: <absolute-demo-directory>
# exit 0; stderr empty
$ crucible init ./demo
error CRU-CONFLICT: <absolute-demo-directory>: target is not empty; choose an empty directory.
# exit 1; original bytes unchanged
$ crucible validate --workspace ./demo
Valid workspace: <absolute-demo-directory> (0 services)
# exit 0; stderr empty; no writes
$ crucible service create catalog-api
Option '--template' is required.
Usage: crucible service create <name> --template <id> [options]
# exit 2; no writes (parser diagnostic wording may vary)
$ crucible validate --workspace ./broken
error CRU-VERSION: crucible.json $.schemaVersion: unsupported version 2; use version 1 or a compatible Crucible version.
# exit 1; no writes
```

Successful creation prints `Created service: <name> (<relative-path>)` after committed registration. Valid nonempty validation uses the same line with the actual count. Use invariant count formatting. Do not promise aggregated diagnostic ordering: return the first error in this precedence, with stderr otherwise empty on clean success:

1. Parse grammar; then workspace/manifest access and input bounds/UTF-8 checks.
2. JSON syntax, including duplicate properties (the parser's first error).
3. Root shape and schema version, before interpreting service entries; unsupported integer versions return `CRU-VERSION`.
4. Shape/unknown fields/required values in the supported schema; then service identities and paths in array order; then filesystem checks in that order.

Use `CRU-SYNTAX` for malformed JSON, `CRU-SCHEMA` for missing/unknown/type/unsupported-kind violations, `CRU-IDENTITY` for names/duplicates, `CRU-PATH` for path grammar/overlap/casing/link/containment, `CRU-IO` for missing/unreadable inputs or write failure, `CRU-CONFLICT` for occupied initialization/creation destinations or detected concurrent edits, `CRU-TEMPLATE` for unknown IDs, `CRU-CANCELLED` for precommit cancellation, and `CRU-INTERNAL` for unexpected failures. Within a shape containing several errors, the first field reported is implementation-defined; tests must not assume a full sorted report.

### Invalid examples and required delivery observations

Each row is independent. Unless a filesystem condition is stated, use an accessible ordinary workspace; valid registered directories must be provisioned as fixture data. Every failure returns 1 and preserves all input bytes; command syntax failures return 2.

| Input/condition | Expected diagnostic/boundary |
| --- | --- |
| `{"schemaVersion":1,"services":[]` | `CRU-SYNTAX`, line/column. |
| `{"schemaVersion":1,"schemaVersion":1,"services":[]}` | `CRU-SYNTAX`, duplicate key rejected. |
| `{"schemaVersion":2,"services":[]}` | `CRU-VERSION`, no migration/write. |
| `{"schemaVersion":"1","services":[]}` | `CRU-SCHEMA`, `$.schemaVersion` numeric literal required. |
| `{"schemaVersion":1.0,"services":[]}` | `CRU-SCHEMA`, integer literal token required. |
| `{"schemaVersion":1,"services":null}` | `CRU-SCHEMA`, `$.services` array required. |
| `{"schemaVersion":1}` | `CRU-SCHEMA`, missing `$.services`. |
| `{"schemaVersion":1,"services":[],"provider":"docker"}` | `CRU-SCHEMA`, unknown `$.provider`. |
| `{"schemaVersion":1,"Services":[]}` | `CRU-SCHEMA`, wrong-case/unknown field. |
| Service `{"name":"catalog-api","kind":"api"}` | `CRU-SCHEMA`, missing service path. |
| Service `{"name":"Catalog","kind":"api","path":"services/catalog"}` | `CRU-IDENTITY`, no automatic normalization. |
| Two entries named `catalog-api` at different paths | `CRU-IDENTITY`, duplicate second name. |
| Path `../outside`, `/outside`, `C:/outside`, `services\\catalog`, `services//catalog`, `services/../catalog`, or `services/con` | `CRU-PATH`, field location and reason. |
| Paths `services/catalog` and `services/catalog/child` | `CRU-PATH`, overlapping second path. |
| Path `services/catalog` but actual spelling `Services/catalog` | `CRU-PATH` on Windows and Linux. |
| Manifest, workspace ancestor, or `services` is a symlink/junction; dangling destination link | `CRU-PATH`; no following/repair/deletion. |
| Registered directory absent; manifest absent/unreadable | `CRU-IO`; validation creates nothing. |
| Creation destination already exists, including an empty directory | `CRU-CONFLICT`; preserve it. |
| Accepted minified input whose complete normalized/appended candidate exceeds 1,048,576 bytes | `CRU-SCHEMA`, exit 1 before generation or temporary writes; preserve original bytes and leave destination absent. |

Additional CRU-24 fixtures must cover nested unknown/duplicate properties, comments/trailing commas, malformed UTF-8, input bounds, device names, equal paths and ordinary service-folder existence. Help tests cover all leaves/groups, required/unknown/repeated options, equals form, quotes/spaces, `--`, casing, extra arguments, help precedence and no mutation. These are delivery obligations, not tests supplied by this ADR PR.

CRU-26 must also exercise the fully serialized candidate at exactly the byte limit and immediately over it, an accepted minified input whose normalization alone exceeds it, and an append that crosses it. Assert diagnostics/exit, original-byte preservation and absence of staging/final output/temporary manifest on rejection; accepted candidates must remain readable after registration. As a decision-level counterexample, 13,000 entries named `s0` through `s12999` at `services/sN` occupy 705,812 minified bytes, but appending `new-api` and applying the required formatting produces 1,147,917 bytes. Registered directories must exist in delivery fixtures; this arithmetic is not a product test.

### Service registration and CRU-30 coordination

The shared invariant is that a committed manifest never intentionally registers incomplete output. CRU-26 implements and injects ordinary failures around this boundary; CRU-30 must choose a generator compatible with it:

1. Read/validate the existing manifest and target, resolve the real catalog ID, and validate substitutions/prerequisites before mutation. Capture original manifest bytes. Construct the complete appended candidate in the required serialized form and validate its declarations and reader bounds as specified above; reject an invalid/oversized candidate with `CRU-SCHEMA`/exit 1 before generating output or writing a temporary manifest. Reject conflicts rather than overwrite.
2. Generate complete output in uniquely owned staging within the workspace/on the destination filesystem. Keep restore/build/network execution separate. Do not register staging. Write the already validated candidate bytes to a fully written temporary manifest beside `crucible.json`; do not reserialize a different representation or truncate the live file.
3. Recheck original bytes and affected entries. Publish complete output to the absent final destination without overwrite. Keep a precise ledger of newly created files/directories; never recursively delete a pre-existing parent such as `services`.
4. Replace the manifest last using a same-filesystem replacement primitive. Do not implement replacement by deleting the old manifest first or copying into its open path. The successful replacement is the commit point; do not honor cancellation between confirmed commit and successful reporting.
5. On error/cancellation before confirmed commit, reconcile manifest readback. If it is still the original, remove only owned staging/final output, the owned temporary manifest, and newly created empty parents; original manifest bytes remain unchanged. If it equals the complete candidate, treat registration as committed and keep final output. If readback is inaccessible or neither original nor candidate, report an indeterminate operation, retain owned artifacts and list their paths; do not claim rollback or retry destructively.
6. After confirmed commit or confirmed rollback, remove any remaining owned temporary manifest/staging. Report every retained owned path if cleanup fails. A cleanup warning after confirmed commit does not undo success or remove final service output.

The entire manifest replacement can normalize formatting as documented above. After failure, never claim that an unregistered retained directory is a successfully created service. A retry fails on occupied output until the developer inspects/removes the reported owned remainder. Cancellation before commit uses 130; an uncertain I/O outcome uses 1. A successfully initialized manifest uses analogous create-new/owned cleanup discipline, without staging a service.

This is ordinary failure consistency under single-writer assumptions, not a transaction spanning directories and manifest. A crash can leave staging/unregistered complete output; no startup recovery or power-loss durability is promised. [File.Replace](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.replace?view=net-10.0) documents replacement and failure cases, not this multi-file guarantee. CRU-30 must agree on staging ownership, publication and cleanup before either ADR is accepted. A mechanism needing global installation, network generation, extra public inputs or a conflicting commit order requires joint proposal revision, not silent delivery changes.

## Consequences

The manifest is small, explicit and read-only under validation; typo rejection prevents accidentally ignored configuration. Strict fields, lowercase portable paths and rejecting linked ancestors impose compatibility/authoring restrictions. JSON cannot retain comments, and successful registration deliberately normalizes formatting. Future schema extensions need coordinated reader/version changes.

System.CommandLine removes substantial generic parsing work but adds package updates and adapter tests to CLI. Core remains reusable, and no speculative infrastructure project is introduced. The proposed input bounds and simple path grammar are policy choices, not measured performance limits. Windows/Linux filesystem differences require delivery tests; local Windows probes are insufficient Linux evidence.

Output-first/manifest-last prevents ordinary failures from advertising incomplete services, at the cost of possible orphan output and explicit manual inspection. Cleanup itself can fail. Normalization/recheck does not make concurrent writers safe. Production use needs a deliberate migration/support and recovery policy before broadening schema, multi-user editing, filesystem types or operational claims. No deployment, resource cost or cloud permission is involved.

## Learning

Evaluation date: December 11, 2026; source `2d90521`, SDK 10.0.116, Windows. Disposable probes live only in ignored local artifacts; they are not product source or acceptance tests.

| Experiment | Observed evidence | Limit |
| --- | --- | --- |
| `dotnet run --project artifacts/cru29-probe --configuration Release` | Empty/one-service JSON parsed; duplicate key, comment and trailing comma rejected with `JsonDocumentOptions.AllowDuplicateProperties = false`, depth 32. | Proves native parser capability, not the proposed complete semantic validator. Initial scratch builds failed style/analyzer rules; formatting and code fixes resolved them without gate changes. |
| Same probe: sibling-prefix path | A sibling named `<root>-sibling` passed naive `StartsWith(root)` but `GetRelativePath` identified `..`. | Demonstrates why component containment is required; not a full path-security test. |
| Same probe: real Windows junction | `mklink /J` created an owned junction and `FileAttributes.ReparsePoint` detected it; the link was removed before owned temporary-directory cleanup. | No Unix symlink, dangling-link or adversarial race experiment was run. |
| Same probe: injected precommit model I/O failure | Original manifest bytes compared equal and owned output was removed. | A control-flow model only; no generator/replacement/cleanup-failure/crash/cancellation implementation was verified. CRU-26 owns those tests. |
| Isolated console using System.CommandLine 3.0.1, Release build and actual invocations | Nested commands, required template, paths with spaces, duplicate/unknown options, extra args, case sensitivity and help/version were exercised. Parse errors defaulted to 1; help exited 0 and masked an unknown option. | A second configured probe mapped parse errors to 2, disabled response expansion/bundles and restricted aliases. It also observed colon value separators, ignored bracket directive tokens and option-like string values. The proposed directive guard and product adapter still need CRU-23 tests. No claim of existing product commands. |

[.NET 10 library documentation](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries) confirms duplicate-property controls and strict serializer options; [unmapped-member handling](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/missing-members) explains explicit rejection rather than the permissive default. The probe showed that using the platform parser can enforce syntax policy without another package; it did not establish that JSON is universally better than YAML. The command probe exposed defaults that would otherwise have been mistaken for application policy.

Before acceptance, review the exact CRU-30 proposal against the shared boundary. Before delivery acceptance, CRU-23/24 must exercise real process output and manifest/path/link failures, and CRU-26 must exercise generator/registration failure, cancellation and preservation. Do not infer these outcomes from bootstrap smoke tests or this document's examples.

## Revisit Criteria

Reopen the decision before a second service kind, a schema/layout/version change or migrations; if repeated editing failures justify comments/format preservation; if the parser cannot express a required command without substantial adaptation; if package compatibility changes; if linked workspaces become a supported requirement; or before multi-writer/network-filesystem use or crash recovery is promised. Reevaluate bounds if legitimate workspaces exceed 1 MiB/depth 32, and path rules if a supported platform cannot meet them.

Proposed record action: retain CRU-29 as an ADR in Submitted with this reviewed recommendation/evidence linked from its development handoff; preserve existing relationships. CRU-23/24/25/26 already depend on CRU-29; no new issues or link changes are required. CRU-30 stays unchanged and Submitted. Acceptance must name the maintainer/date and the jointly agreed contract on YouTrack. Product implementation belongs to the delivery tasks after their decision gates resolve. This PR remains unmerged until the user authorizes the joint outcome.
