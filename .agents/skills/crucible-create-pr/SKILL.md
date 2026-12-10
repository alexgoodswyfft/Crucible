---
name: crucible-create-pr
description: >-
  Prepare and, when authorized, publish a traceable Crucible pull request from
  an implemented CRU task. Use for PR title/body, target and verification
  preflight or draft publication, not ticket implementation or PR review.
---

# Crucible PR creation

Turn the implemented task into a scoped, reviewable pull request. Follow the [shared workflow contract](../../../docs/agent-workflows.md) for authority, failures and handoff; this skill adds publication mechanics, not permission.

## Establish scope and target

Read the [repository instructions](../../../AGENTS.md), [README](../../../README.md), [roadmap](../../../ROADMAP.md), applicable nested instructions and lessons. Retrieve each associated CRU task's current objective, acceptance criteria, dependencies, relevant comments and [ADRs](../../../docs/adr.md). Verify prerequisite evidence rather than inferring readiness from file presence or an old checklist. Identify any missing access, decision or acceptance evidence before publication.

Inspect worktrees, status, remotes, branch/upstream and revision. Establish the intended repository owner/name, push remote, head branch and base branch from the request and authoritative repository configuration. Do not treat a branch's upstream as proof of the intended PR base or assume `origin` is the correct publishing repository. Resolve a wrong or ambiguous target before any push/create.

Refresh the relevant base/head refs when access permits. Review the complete proposed base-to-head delta, commits, staged/unstaged changes and untracked candidates. Read affected context and map the actual delta to the tickets; surface unrelated files/hunks and preserve them. Stage/commit only task-owned changes when needed and authorized by the requested publication. Never publish an unreviewed delta, silently include user edits or discard them to obtain a clean tree. Combined tickets need explicit scope and evidence for each.

## Verify and prepare the payload

Run all required checks from the [quality guide](../../../docs/quality.md) and task-specific acceptance checks. Record exact commands/results and the source revision plus any uncommitted task delta they cover. If the reviewed content or base changes, reassess the diff and repeat affected verification before publication. A previous green run for different content is not current evidence.

Failed, blocked or unrun required checks and unsupported criteria remain visible and stop normal publication. Fix reversible in-scope failures under existing implementation authority, or hand off the precise failure and next action. If the user explicitly requests a draft to share incomplete work, describe each limitation clearly; that exception does not grant merge readiness or permit unrelated changes or an incorrect target. Do not weaken gates or manufacture evidence.

Prepare a concise title naming the concrete change and CRU key(s). Use the repository PR template if present; otherwise include the following content without forcing empty sections:

- Linked CRU issue(s), problem and resulting behavior, scope/exclusions and relevant decisions/ADR links. If an issue URL is machine-local, use its key in committed material and disclose the access limitation in the PR.
- Acceptance evidence for each task, exact check commands/results, reviewed revision and significant untested behavior. Distinguish existing smoke coverage from workflow behavior.
- Risks, blocked/skipped checks and pending acceptance or operational work; say when no new ADR is needed and why when useful.

Keep historical task evidence accurate. Do not describe local verification as hosted CI, review approval, merge or ticket acceptance. Prepare the exact repository/head/base/draft/title/body before seeking any missing publication grant. Recognize existing action-specific authorization; a request to create this PR includes the necessary scoped commit/push, without requiring repeated approval. A request only to prepare a PR does not.

## Publish within the grant

Immediately before writing, recheck authorization, status, remote head/base, final scoped commit/diff and existing PRs. Look for the same repository, head repository/branch and base across relevant pages, including closed/merged records; titles alone are not identity. An existing matching open PR should be reported/reused; update its content only when authorized. A closed/merged match needs history/scope reconciliation rather than an automatic duplicate.

Use the available GitHub connector for supported PR operations; use local Git for the scoped commit/push. Default an authorized new PR to draft. Push only the intended branch with a normal push; reconcile divergence rather than force-pushing. If a write is rejected or its outcome uncertain, stop dependent writes and inspect remote state before retrying. For a timed-out create, search/read matching PRs first; if reads are unavailable, report the unknown outcome instead of creating again.

Read back the PR and verify its URL, repository, head branch/SHA, base, draft state and title/body against the prepared result. Check that the published head matches the locally verified commit; investigate mismatches before claiming success. Attach the PR to the chat when supported. A connector response alone is insufficient readback.

## Handoff

Return the verified PR link or prepared payload, source/published revision, ticket mapping, checks/results, risks and exact remaining action. Observe hosted checks on the published head when available, reporting pending/failing/success separately from local evidence. Publication does not authorize review submission, merge, ticket comments or state changes. Prepare ticket extent/evidence/learning locally if those writes are not authorized.

Use the [creation scenarios](../../../docs/agent-workflow-scenarios.md#pr-creation-skill-cases) for behavioral verification. Packaging, actual root/nested host discovery and description routing are separate evidence; simulated publication is not live GitHub integration or the CRU-18 rehearsal.
