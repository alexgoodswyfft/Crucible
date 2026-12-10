---
name: crucible-plan
description: >-
  Plan or refine Crucible milestones and CRU tickets into reviewable backlog
  proposals, including specifically approved YouTrack issue creation. Use for
  roadmap-to-issue planning and dependency/acceptance refinement, not product
  implementation or PR review.
---

# Crucible planning

Turn the requested milestone, capability or existing CRU issue into a scoped proposal before making backlog changes. Follow the [shared workflow contract](../../../docs/agent-workflows.md) for authority, states, failures and evidence; this skill adds planning mechanics, not permission.

## Establish the planning boundary

Read the repository's [instructions](../../../AGENTS.md), [README](../../../README.md), [roadmap](../../../ROADMAP.md), applicable nested instructions and lessons. Identify the requested target, current milestone, exclusions and existing session authorization. A later milestone may be proposed without authorizing implementation or issue creation.

Use available YouTrack tools to read the current CRU field schema, relevant backlog and authoritative issue details. Check types, states, required fields, hierarchy, dependencies and linked ADRs. Follow all search pages; a title-only search or the first page is not sufficient duplicate detection. If access is unavailable, state which facts are unverified and prepare a conditional proposal from the supplied evidence without inventing issue state or schema support.

For an existing issue, read its parent, children, acceptance criteria and dependencies before adding decomposition. For a milestone, start with its roadmap outcome/exit gate and existing milestone issues. Reuse accepted decisions and preserve settled scope; do not reopen architecture or expand the roadmap implicitly.

## Refine the outcome

Choose the depth needed for the request:

- **Milestone planning:** propose an Epic for the milestone only if no suitable one exists, independently deliverable Features, and session-sized Tasks that prove the vertical slices. Include ADR proposals only where a consequential unresolved choice needs one.
- **Ticket planning:** map the existing objective and criteria to an execution sequence or proposed children. Reuse suitable children and dependencies rather than recreating their work or forcing an Epic/Feature layer into a Task plan.

Compare intended behavior, boundaries, acceptance and parentage with existing work, including differently named candidates and resolved issues. Classify each outcome as reuse, proposed new issue or proposed refinement of an existing issue, citing the matching keys and rationale. A partial overlap calls for a scoped delta, not another copy of the whole outcome. Leave an ambiguous overlap as a question only when the answer affects scope or the approved write.

Separate a dependency that blocks implementation from one that blocks planning. Continue independent refinement while showing the unresolved task/decision, affected work and exact required next action. An unresolved ADR remains a proposal; use the [ADR conventions](../../../docs/adr.md) for its six sections and lifecycle. If the schema lacks `ADR`, retain the decision proposal locally and name the administrator action needed. Do not substitute another type, accept the decision or bypass it.

## Produce the reviewable proposal

Use existing keys and stable local labels for proposed records. Make the relationships and payloads concrete enough to review before writes:

| Item | Required proposal content |
| --- | --- |
| Planning boundary | Requested outcome, source revision/evidence, milestone, exclusions and assumptions. |
| Each issue | Existing key or proposed label, action (reuse/create/refine), type, title, objective, scope/exclusions, parent and testable acceptance criteria. |
| Task verification | Observable checks for success/failure and meaningful boundary cases; infrastructure work needs real lifecycle evidence at its delivery stage. |
| Dependencies | Exact prerequisite keys/labels, direction and rationale, current state and whether implementation is blocked. Check for cycles and unresolved references. |
| Decisions | Existing ADR links or proposed records with context, viable alternatives, rationale, consequences, learning and revisit criteria; recommendations remain unaccepted. |
| Delivery sequence | Independently deliverable slices, dependency order, decision gates and useful preparation that can proceed now. |
| Proposed writes | Exact create/update/link actions, target project/parents, schema-required fields, descriptions and link directions; list reused records separately. |

For Epic/Feature proposals, state their outcome and exit gate. For Tasks, include the verification evidence and learning/debrief expected at handoff. Do not invent an assignee, date, estimate or configuration change to fill a template.

Validate the proposal against the requested scope, roadmap gate, schema, existing work and dependency graph. Expose missing required decisions or fields before requesting approval. A default dry run ends with the proposal, blockers and next action; no issue, draft, comment, link or state mutation is permitted by planning alone. Requested local planning artifacts are allowed under the shared contract.

## Apply only an approved batch

If the session already authorizes the exact proposed actions, continue within that grant. Otherwise finish the concrete proposal and verification before asking for the missing authorization. Approval to create a subset does not approve other creates, updates to reused issues or ticket-state changes.

1. Re-read the relevant schema, target records, authorization and duplicate candidates immediately before writing. If new matching work appeared, reuse it where consistent with the grant and report the reduced create set; do not modify it without authorization. A material change to the approved result needs reconciliation first.
2. Map proposed labels to existing/read-back keys. Create approved parents before children and supply schema-required fields. Never create an unapproved parent merely to make an approved child possible.
3. Read back each created/updated issue and compare type, title, description, intended parent, required fields and proposed state with the reviewed payload. Resolve a mismatch before dependent writes; a returned ID alone is not success.
4. Apply only approved relationships using mapped keys. Verify parent/child hierarchy and delivery `depends on` prerequisite direction. Use `relates to` for ADR traceability and delivery `depends on` ADR for a required unresolved decision. Re-read both ends where needed to prove the intended relationship.
5. Reconcile the final result against the approved action list: created/reused/refined keys, hierarchy, dependencies, unresolved blockers and any omitted or unknown action. Report verified URLs/keys and remaining work without claiming implementation or decision acceptance.

On partial success, permission failure or uncertain response, follow the shared contract: stop affected writes, retain confirmed keys and payloads, inspect current state before retrying, and hand off uncertainty when reconciliation is unavailable. A missing required type/permission does not justify an alternate write. Cancellation stops remaining actions; it does not authorize rollback of earlier effects.

## Handoff and verification

Return the proposal or verified action mapping, acceptance/verification plan, decisions/blockers, authorization still needed and a brief learning note. Keep proposed, created and accepted work distinct. Prepare task evidence locally when its publication is not authorized.

Use the [planning scenarios](../../../docs/agent-workflow-scenarios.md#planning-skill-cases) to verify dry-run effects, semantic duplicates, missing ADR support, blocked work and approved creation/readback in isolation. Metadata validation and actual root/nested host discovery are separate checks. Simulated issue operations do not prove live YouTrack behavior; no live fixture creation is implied by this skill's tests.
