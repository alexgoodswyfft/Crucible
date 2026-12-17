# Engineering lessons

## Portable repository content

Commit repository-relative paths and portable commands. Keep developer-specific checkout locations in chat attachments or local tooling state. Before handoff, scan tracked files and intended new files for drive-qualified paths, user home directories and machine-local URLs, including instructions and execution notes. Reference an issue by its key when its available URL is only a local service address.

## Runner selection

Check GitHub's current runner labels when planning CI. Follow the project's requested runner policy; use `ubuntu-latest` here and keep SDK/tool pins independent. An explicit OS-version pin needs a concrete compatibility reason and revisit criteria. Do not treat verification on an older local container as proof of the selected hosted image.

## Test-report presentation

Define where reviewers will read test results when planning CI reporting. Distinguish report-file validation, artifact retention and readable presentation; a valid stored TRX alone does not provide a reviewer-facing report. Verify the visible summary and failure details as well as the downloadable data.

Evaluate established reporting actions before adding custom parsing or rendering scripts. Prefer the user's selected tool when it meets the contract, and check its current behavior and permissions rather than copying older examples. Keep test execution failure authoritative and verify readable output on GitHub.

## Mutable delivery status

Record PR state as a dated observation tied to the read-back revision; preserve original creation evidence as history. Re-read draft/open/merged state before handoff and avoid undated claims such as "PR remains draft", which can become false after a maintainer changes the PR state.

## Reader and writer bounds

Check the complete serialized candidate against reader limits before mutation. Normalization, escaping, whitespace and appended data can make a valid input produce unreadable output. Include exact-limit, over-limit, normalization-expansion and append-expansion cases in the delivery verification contract.

## Combined change verification

Verify cooperating PRs together using the real configured checks. A conflict-free merge tree and green individual CI do not prove their combination passes lint or preserves shared contracts. Confirm that file discovery scans the expected files; a zero-file lint run is not evidence for those files.

## Dependency changes during planning

When a prerequisite changes during planning, refresh its YouTrack resolution and the PR merge revision separately. Compare the planning base with remote main, reconcile the checklist with the merged files and rerun affected checks before reporting readiness.
