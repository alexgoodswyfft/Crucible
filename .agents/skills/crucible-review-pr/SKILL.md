---
name: crucible-review-pr
description: >-
  Review a Crucible pull request against its CRU tasks, decisions and engineering
  standards, producing prioritized findings with evidence. Use for independent
  PR assessment, not implementation, PR creation or automatic review submission.
---

# Crucible PR review

Produce an evidence-based independent assessment of the requested PR. Follow the [shared workflow contract](../../../docs/agent-workflows.md) for authority, failures and handoff; review does not itself authorize fixes or external writes.

## Establish the review snapshot

Read the [repository instructions](../../../AGENTS.md), [README](../../../README.md), [roadmap](../../../ROADMAP.md), applicable nested instructions and lessons. Identify the requested repository/PR, base and head branches/SHAs, associated CRU tasks, scope/exclusions and existing authorization. Retrieve current ticket criteria, dependencies, relevant discussion and [ADRs](../../../docs/adr.md); do not substitute the PR description's claims for authoritative acceptance evidence. Report missing access or unresolved decisions and their effect on coverage.

Read PR metadata, commits, complete changed-file list/diff and relevant existing review discussions across all result pages. Read enough full-file context, callers, tests and configuration to establish behavior and attribution. Detect omitted/truncated diffs and retrieve the missing content before claiming full coverage. Anchor the review to exact base/head SHAs; distinguish introduced defects from pre-existing problems and confirm that an existing finding remains relevant before repeating it.

Inspect worktree status and ownership before checks. Preserve the reviewed implementation and unrelated user bytes. Use an isolated checkout/output directory for verification that can modify files; do not checkout over changes, fix code, reformat source or stage/commit anything by default. When independence matters, use a fresh reviewer with the raw request, diff and relevant sources, without author conclusions or expected findings. The responsible reviewer still inspects evidence and owns the result.

## Assess observable contracts

Scale depth to the change while covering behavior and failure/boundary cases, architecture/dependency direction, applicable coding standards, security, reliability, meaningful tests and every in-scope acceptance criterion. Review workflow instructions for actual authority, scope, failure and reconciliation behavior when the PR changes skills. Do not demand speculative abstractions, unrelated cleanup or later-milestone work.

Use the [quality guide](../../../docs/quality.md) for required checks and interpret their actual coverage. Inspect test assertions and failure paths rather than treating a green smoke test as behavior proof. Run focused reproductions or isolated checks when they resolve a suspected defect; record exact commands, results and reviewed revision. Distinguish personally run checks, author-reported results and observed hosted CI. Unsupported checks/criteria remain limitations, never invented passes.

For each potential finding, establish the trigger, concrete consequence, connection to this delta and supporting evidence. Prefer a narrow changed-line location and a reproducible example, relevant contract or actual diagnostic. Discard speculative or stylistic preferences already settled by project policy. Missing tests warrant a finding when a specific regression or required boundary remains exposed; identify that behavior rather than asking generically for more tests.

## Report findings and uncertainty

Lead with actionable findings ordered by severity. Use the host's review-comment format when available; each finding should include:

- Severity (`P0` critical, `P1` high, `P2` normal, `P3` low), concise action-oriented title and repository path/narrow line location.
- The triggering condition and observable consequence, with evidence and any relevant ticket/standard/ADR. Explain the defect without prescribing a broad redesign.

Keep questions and missing context separate from confirmed findings. If none are supported, say no actionable findings; do not invent issues to fill a template. Include reviewed base/head, coverage, check results and material limitations. A clean review is not proof of every possible behavior or a submitted approval.

Re-read the PR head/base before final handoff or an authorized submission. If either moved, inspect the new delta and reassess affected findings/checks, or explicitly limit the result to the old snapshot and leave the new head unreviewed. Do not present a stale review as current.

## Submission and handoff

A plain review request ends with the local report. It grants no code edits, remote comments, approval, request-changes action, merge or ticket update. If submission is separately authorized, prepare the exact event/body/comments for the reviewed SHA, confirm the grant still covers that target and use the shared write/readback protocol. Never change an authorized comment into an approval or infer a merge grant. If GitHub disallows self-approval, report the limitation rather than changing identities or substituting a different action.

Return findings/questions, snapshot, evidence and pending next action. Keep local review, remote submission, CI, merge and ticket acceptance distinct. Prepare task evidence/learning locally unless ticket writes are authorized. On denied or uncertain submission, reconcile the existing review/comments before retrying; report confirmed and unknown effects if readback is unavailable.

Use the [review scenarios](../../../docs/agent-workflow-scenarios.md#pr-review-skill-cases) for seeded and clean cases. Metadata/references, actual root/nested host discovery and description routing are separate checks; isolated or simulated cases do not establish live submission or the CRU-18 integrated rehearsal.
