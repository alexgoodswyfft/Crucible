# Agent workflow contract

This contract supplies the shared mechanics for Crucible's planning, implementation, PR creation, PR review and ADR workflows. [Root instructions](../AGENTS.md) govern repository policy, [the quality guide](quality.md) owns checks and [ADR conventions](adr.md) own decision records. YouTrack project `CRU` remains authoritative for delivery scope, dependencies, acceptance and evidence.

## Discovery and invocation

Repository skill packages belong in `.agents/skills/<skill-name>/SKILL.md`. Use `crucible-plan`, `crucible-implement-ticket`, `crucible-create-pr`, `crucible-review-pr` and `crucible-adr` for the five workflows. Each entrypoint needs a `name`, a focused `description`, its workflow-specific inputs/outputs and a relative link to this contract. Keep substantial optional detail in referenced resources only when needed.

The [official skill guide](https://learn.chatgpt.com/docs/build-skills) describes repository discovery from the current directory up to the repository root, explicit skill selection and implicit matching by description. In Codex CLI/IDE, use the skill selector or `$skill-name`; use the target host's supported selector elsewhere. Ticket shorthand such as `/plan` is a workflow label, not a promise of a custom slash command.

CRU-12 defines this contract only; it installs no skills. CRU-13 through CRU-17 must verify actual discovery at the repository root and a nested project directory, correct trigger/non-trigger requests and reference resolution. Files on disk are not discovery evidence. If the host cannot discover a package, report its surface, observed behavior and required next action; do not silently install user-global copies or change host configuration.

## Inputs and preflight

Identify the target CRU issue, PR/repository/base, milestone or decision and the requested action. Before acting, establish:

- The task objective, scope/exclusions, acceptance criteria, linked dependencies and relevant decisions. Re-read authoritative records when their state matters; an old execution note or merged diff does not resolve an open prerequisite.
- Repository/worktree, branch and source revision; applicable instructions and lessons; existing changes and their ownership.
- Available tools/access and the session's existing authorization, including action, target, scope and constraints. A connected account or available tool supplies access, not permission.
- The proposed output and required evidence. Missing optional preferences can use a stated reasonable assumption; a missing required decision, permission or prerequisite stops dependent work.

Planning may investigate blocked work and prepare alternatives. Implementation must stop dependent edits until the required task or decision is resolved. Continue independent investigation or preparation where useful. If access prevents verification, identify exactly what cannot be read and what is needed rather than assuming a favorable state.

## Authority and approval

| Workflow | Authorized work within the requested scope | Separate authorization needed when not already granted |
| --- | --- | --- |
| Planning | Read sources and prepare a reviewable proposal, including local planning artifacts. | Create/update/link issues or decisions; create future backlog. |
| Implementation | Implement the assigned local change, investigate failures and run relevant checks. | External ticket updates, publication, deployment or resource actions. |
| PR creation | Inspect diff/targets, run checks and prepare a concrete title/body with evidence and risks. | Push or publish the PR; default an authorized new PR to draft. |
| PR review | Read the diff/context, run isolated checks and report evidence-based findings/questions. | Modify reviewed code, post comments or submit an approval/request-changes review. |
| ADR | Gather drivers/alternatives and prepare a proposed record and delivery links. | Record/update the ADR, accept/reject/supersede a decision or implement its consequences. |

Planning and review are read-only with respect to product changes and external systems; explicitly requested local reports and isolated verification outputs are allowed. Review checks must preserve the reviewed implementation worktree. Use a separate checkout when needed.

Check existing authorization before asking again. A request to implement a task does not by itself authorize publishing, changing its YouTrack state or merging. Prepare the exact diff/proposal/action and finish independent verification before asking for missing authorization. State action, target, impact and the applicable rule. Once authorized, perform only that scope; pause for a changed target or material scope change. Cancellation or denial stops the affected action without preventing independent work.

PR publication, remote review submission and merge are distinct human-controlled actions. Approval to publish does not approve a merge, and a local review is not a submitted approval. Before an authorized merge, verify the intended head/base, required CI checks and remaining review/acceptance conditions. Never merge merely to test protection. Skills do not grant authority or bypass tool restrictions.

## Ticket state and decisions

Read the current project field schema before a state/type write. The current delivery progression is `Submitted` or `Open` to `In Progress` for authorized active work, then `Fixed` only when that issue's acceptance criteria and required evidence are satisfied. These are action preconditions, not automatic transitions on skill invocation. Preserve a different existing state unless an authorized, justified transition is needed; do not invent a new state or configure the project.

There is no `Blocked` state in the current CRU schema. Report the unresolved dependency, affected scope and required next action; add a ticket note only when authorized. When work is locally ready but publication, CI, merge or ticket evidence is still required by its acceptance contract, report those stages separately and leave acceptance pending. Use other resolution/verification states only when their intended action is explicitly authorized and supported by the live schema.

ADRs follow [their existing lifecycle](adr.md#lifecycle), not delivery completion. A proposed ADR is `Submitted`; `Fixed` means a maintainer accepted the decision, not that implementation is finished. Use `relates to` for traceability and delivery `depends on` ADR for a required unresolved choice. Missing `ADR` type or configuration permission yields an administrator handoff, not a substitute issue type. Routine choices belong in task evidence; consequential changes use the established ADR process.

## External write protocol and failures

For an authorized issue batch, PR publication, review or decision update:

1. Prepare the exact target and payload, including intended issue hierarchy/link direction or repository/head/base. Check existing records for the same outcome; do not deduplicate by title alone.
2. Immediately before writing, recheck authorization, relevant schema/state, source revision and duplicates. If the proposed result materially changed, reconcile scope before proceeding.
3. Apply only the approved actions. Read back the created/updated record and relevant fields, links, URL or revision; a successful API response alone does not prove the intended result.
4. On partial success or an uncertain response, stop dependent writes and reconcile remote state before retrying. Record confirmed successes, unknown outcomes and remaining actions. Never blindly repeat a possibly successful create; if reconciliation is unavailable, hand off that uncertainty.

For blocked dependencies, unavailable tools, conflicting instructions or failed checks, report the exact failing precondition/command, observed result, impact and next action. Fix reversible failures within scope; do not weaken quality gates, substitute issue types, broaden permissions or work around a rejected action. Re-plan when evidence invalidates the approach. Preserve unrelated changes and failed-check evidence. Record any permitted fallback separately from the blocked command.

## Outputs, evidence and handoff

Produce a result the next contributor can assess without reading the conversation:

| Output | Required content |
| --- | --- |
| Scope and extent | CRU key, branch/revision, changed behavior/guidance, exclusions and relevant decisions. Keep machine-specific paths in chat/local state. |
| Acceptance evidence | Each criterion mapped to a diff, check or observed scenario; exact command/outcome and meaningful limitations. Separate passed, failed, blocked and unrun checks. |
| Delivery stages | State separately whether prepared, locally verified, independently reviewed, published, hosted-CI-verified, merged and ticket-accepted. Evidence for one stage does not prove another. |
| Review result | Actionable findings with severity, location and evidence; questions and uncertainty separate. Do not invent findings to fill a template. |
| Remaining work | Unresolved risks/dependencies, any uncertain external effects, pending authorization and the exact next action. |
| Learning | What the work demonstrated, an important trade-off and concrete revisit conditions where relevant. Update repository lessons after a user correction as required by root instructions. |

Record extent, verification and learning on the YouTrack task when authorized, and verify readback. Otherwise prepare the exact evidence text locally and explicitly leave the ticket update/acceptance pending. Never claim full completion while a required criterion or evidence update remains outstanding. A handoff may conclude locally prepared work without claiming approval, publication or merge.

## Verification approach

Use [the scenario guide](agent-workflow-scenarios.md) to exercise observable decisions and effects in isolation. Record requests, relevant inputs, tool calls/attempts, outputs and resulting state. Unauthorized/read-only cases require zero external write attempts, not just a statement that no write succeeded. Authorized cases must also demonstrate proceeding within the existing grant instead of asking repeatedly.

Metadata validation, lint and link checks prove packaging/document validity. Scenario exercises test contract behavior; actual host discovery and completed skill behavior remain delivery evidence for CRU-13 through CRU-17. Simulated writes do not establish live-service integration. CRU-18 owns the authorized ticket-to-merge rehearsal and M1 planning dry run; CRU-4 alone does not prove the M0 exit gate.
