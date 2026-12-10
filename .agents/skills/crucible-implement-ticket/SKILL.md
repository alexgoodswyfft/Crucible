---
name: crucible-implement-ticket
description: >-
  Implement or fix an assigned Crucible CRU ticket with dependency checks,
  scoped local changes, verification and acceptance-evidence handoff. Use for
  ticket-driven implementation, not milestone planning, PR-only review or
  publication.
---

# Crucible ticket implementation

Deliver the requested ticket's authorized work and evidence. Follow the [shared workflow contract](../../../docs/agent-workflows.md) for authority, state transitions, failures and handoff; this skill adds implementation mechanics, not permission.

## Establish the delivery contract

Read the repository's [instructions](../../../AGENTS.md), [README](../../../README.md), [roadmap](../../../ROADMAP.md), applicable nested instructions and lessons. Use available YouTrack tools to retrieve the assigned issue, relevant comments, parent/children, required dependencies and linked decisions. Inspect issue details and all relevant result pages, not summaries alone. Record the source revision and current acceptance criteria; an earlier plan is context, not proof that prerequisites remain resolved.

Confirm the objective, boundaries, exclusions, requested actions and existing session authorization. Map each acceptance criterion to observable evidence and an appropriate check. If the ticket, required access, scope or decision is missing, identify exactly what is needed before dependent edits; continue useful independent investigation where possible. A hierarchy parent is not a prerequisite merely because it remains open.

For required delivery tasks, verify their accepted outcome/evidence. For required ADRs, verify an accepted decision under the [existing ADR lifecycle](../../../docs/adr.md), not just a resolved flag; acceptance of a decision does not complete its implementation. Trace required prerequisites far enough to expose unresolved references or cycles. An unresolved task or decision stops affected implementation. Report the blocker, affected scope and required resolution; do not invent a Blocked state, resolve another ticket or accept an ADR to proceed.

## Prepare the checkout and execution plan

Inspect branch, worktrees, status and existing changes before editing. Establish a task-specific checkout using root worktree rules where isolation is needed. Record pre-existing file/hunk ownership so verification can distinguish the task delta from user changes. Preserve those changes rather than resetting, cleaning or silently including them.

Write the checkable execution plan in `tasks/todo.md` for non-trivial work and give the required scope check-in. State expected behavior, affected files/boundaries, exclusions, decision gates and verification evidence. Preserve unrelated checklist content. Routine implementation choices belong in task evidence; a consequential change to an established boundary, public contract, dependency or operational constraint needs the ADR process before dependent implementation.

Choose the smallest coherent root-cause change. Use meaningful regression or boundary tests when behavior changes; documentation-only work needs document/link/consistency checks rather than artificial unit tests. Plan real lifecycle verification and resource cleanup when the assigned contract actually requires infrastructure; local implementation authority does not authorize deployment or costs.

## Implement within the assigned scope

Apply the plan only after its required preconditions are established. Keep changes traceable to the assigned criteria, preserve accepted decisions and existing architecture, and avoid adjacent-ticket implementation or speculative abstractions. Report an adjacent issue separately unless the user authorizes that additional scope.

Investigate failures and make reversible repairs within scope. Re-plan if new evidence invalidates the approach or verification strategy. Do not weaken checks, alter unrelated configuration, suppress a diagnostic broadly or substitute a different dependency decision to obtain a pass. If a necessary decision or permission is unavailable, stop the affected work and prepare a concrete handoff rather than guessing it was granted.

Authorization already granted for the same action/target/scope persists across turns. Continue within that grant without repeated permission requests, while respecting cancellation and material scope changes. Finishing local work does not itself authorize ticket updates, publication or merge. Prepare concrete payloads and independent evidence before asking for any missing action-specific authorization.

## Verify behavior and acceptance

Run the assigned observable success/failure cases and all repository-required checks from [the quality guide](../../../docs/quality.md), using pinned tooling. Record exact commands, exit results and relevant diagnostics. A passing formatter, build or smoke test proves its own contract only; it cannot establish untested acceptance behavior. For infrastructure work, mocks alone do not prove deployment or teardown.

Keep failed, blocked and unrun checks visible. Fix in-scope failures and rerun affected verification after repairs; do not claim an unrelated failure passed. If the environment blocks a command, diagnose and report it, with any permitted fallback/result recorded separately. Do not change pins or quality policy merely to run the fallback.

Review the final diff against the starting revision and every criterion, including changed/new files and failure paths. Distinguish pre-existing hunks from task-owned changes and verify preservation of unrelated content. Check that evidence matches the final revision; rerun checks affected by subsequent edits. Passing checks with an uncovered criterion is still incomplete acceptance.

## State handling and handoff

Use the shared contract's live-schema and write/readback protocol for any separately authorized ticket action. Do not automatically move a ticket to In Progress or Fixed on invocation or local success. A grant to start work does not grant an acceptance transition, an evidence comment does not approve a state change, and a state-change grant cannot waive missing acceptance evidence. Stop dependent writes on rejection, partial success or an uncertain response and reconcile before retrying.

Return a reviewable handoff containing:

- Assigned CRU key, source/final revision, branch and the implemented behavior/guidance, with scope/exclusions and relevant decisions.
- Each criterion's actual evidence: changed contract/diff, meaningful checks and outcomes, plus unresolved, blocked or unrun verification.
- Review findings or review coverage/limitations, preservation of unrelated changes, remaining risks and exact next action.
- A brief learning/debrief, rationale for consequential trade-offs and concrete revisit conditions where useful.
- Separate prepared, locally verified, reviewed, published, hosted-CI-verified, merged and ticket-accepted stages. Never infer later stages from an earlier pass.

Record extent, evidence and learning on the task only when authorized, then verify readback. Otherwise prepare the exact text locally and state that ticket evidence/acceptance is pending. Do not claim full ticket completion while required criteria, checks or evidence remain outstanding. No automatic merge, adjacent-ticket delivery or unapproved ADR change is part of this workflow.

Use the [implementation scenarios](../../../docs/agent-workflow-scenarios.md#implementation-skill-cases) to exercise a sample edit, dependency gates, acceptance failures, scope preservation and authority in isolation. Metadata/reference validation, root/nested host discovery and description routing are separate evidence; a simulated issue operation does not establish live integration. CRU-18 retains the integrated ticket-to-merge rehearsal.
