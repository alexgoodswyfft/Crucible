---
name: crucible-adr
description: >-
  Evaluate consequential Crucible architecture choices and prepare learning-oriented
  ADR proposals, including specifically approved YouTrack recording and decision
  links. Use for decision drivers, alternatives and trade-offs, not routine ticket
  implementation, backlog decomposition or PR-only review.
---

# Crucible architecture decisions

Turn the requested architecture question into a reviewable recommendation and, when authorized, a linked decision record. Follow the [shared workflow contract](../../../docs/agent-workflows.md) for authority, live-schema checks, failures and evidence, and the [ADR conventions](../../../docs/adr.md) for the six sections, lifecycle and delivery links. This skill grants no recording, acceptance or implementation permission.

## Frame the decision

Read the repository's [instructions](../../../AGENTS.md), [README](../../../README.md), [roadmap](../../../ROADMAP.md), applicable nested instructions and lessons. Identify the decision owner, requested outcome, current milestone, affected CRU work, scope/exclusions and existing session authorization. Distinguish a consequential boundary, public contract, dependency, deployment or operational choice from a routine implementation detail that belongs on its task; do not manufacture an ADR for the latter.

Use available YouTrack tools to retrieve the current CRU field schema, affected issue details/dependencies, relevant comments and existing decisions. Inspect all relevant search pages and candidates by decision context and outcome, not title alone. Reuse accepted decisions and matching proposals; identify predecessor/replacement records when supersession is actually requested. An unavailable source remains explicitly unverified, not evidence of no prior decision. Keep a conditional proposal possible while naming any access or decision that blocks recording or dependent implementation.

Establish the problem, why it needs a decision now, constraints, non-goals and decision drivers. Separate supplied facts and observed evidence from assumptions and unknowns. Ask only for missing information that changes the recommendation or authorized action; continue independent evaluation where possible. Existing accepted boundaries and roadmap scope remain constraints unless the requested decision explicitly revisits them.

## Evaluate and teach the trade-offs

Compare realistic alternatives against the actual drivers, including retaining the current approach when viable. Explain why an option is feasible or ruled out; avoid straw alternatives and unsupported certainty. Consider the costs as well as benefits of the recommendation and what evidence would change it.

Make production implications concrete for the decision: operation and failure recovery, resource ownership/cleanup, security and costs, deployment constraints, compatibility and maintenance where relevant. Preserve local-first constraints. A recommendation does not authorize cloud resources, deployment or an implementation experiment with side effects. Any permitted isolated check supplies evidence only for what it actually observes.

Capture useful learning: explain the mechanism behind the trade-off, what evaluation demonstrated and what remains hypothetical. Prefer explicit uncertainties and a practical validation plan over invented measurements or production claims. Recommend an option with its disadvantages and explain why its trade-offs fit these constraints.

## Prepare the proposed record

Produce a concrete title, target project `CRU`, `Type: ADR`, proposed `State: Submitted`, and the six established sections:

| Section | Decision-specific content |
| --- | --- |
| Context | Problem, timing, drivers, affected work, constraints, assumptions and non-goals. |
| Alternatives | Viable choices compared against the drivers, with trade-offs and evidence. |
| Rationale | Recommendation and why it fits; uncertainty and rejected alternatives. Leave acceptance pending until a maintainer decides. |
| Consequences | Benefits, costs, risks and concrete production/maintenance implications. |
| Learning | Observed findings, their limits, explanation of the trade-offs and further validation needed. |
| Revisit Criteria | Specific events, thresholds or new evidence that should trigger reconsideration. |

List exact proposed actions separately from the prose: create or update which record, intended fields/content and link endpoints/directions. Use stable local labels until an approved create returns a key. Use `relates to` for traceability; when an unresolved choice is required, the **delivery issue depends on the ADR**. Explain affected blocked scope without inventing a Blocked state or treating an open hierarchy parent as a prerequisite. Do not modify delivery tickets merely because they appear in the proposal.

Check consistency with existing decisions and delivery criteria. A default proposal ends here with recommendation, evidence, unresolved questions and exact next action; no issue, saved draft, comment, link or state write follows from evaluation alone. If recording approval is missing, finish the reviewable payload before asking for that action-specific approval and cite the shared contract's authority rule. Honor an existing exact grant without asking again.

## Record only approved actions

Immediately before an authorized write, refresh the schema, target records, matching decisions and authorization. If `ADR` is unavailable, retain the proposal and request administrator action to enable the type; do not substitute a Task or configure the project. Missing access or a permission rejection requires the precise access/administrator handoff, not broader permissions or a different write path. A materially changed proposal or target needs scope reconciliation.

Apply only the approved create/update/link operations and follow the shared write/readback protocol. Verify project, type, title, six-section content, intended state and exact links from the stored records; check the delivery-to-ADR dependency direction. A returned key alone does not prove the requested record or relationships. On rejection, mismatched readback, partial success or uncertain response, stop dependent writes, reconcile confirmed/unknown effects before retrying and never blindly repeat a possibly successful create. If reads are unavailable, retain the uncertainty and exact remaining actions.

Recording a proposal does not accept it. Follow the existing maintainer review lifecycle: Submitted proposal, To be discussed review, then an explicitly authorized outcome recording reviewer/date and Fixed for acceptance or Won't fix for decline. Never infer a maintainer decision from a recommendation or create grant. Supersession follows the existing convention, preserves both records and waits for replacement acceptance before marking the predecessor Obsolete. Approval to record, decide, supersede or implement one action does not grant the others. Accepted decision status proves the choice, not implementation or delivery completion.

## Handoff and verification

Return the proposal or verified record mapping, affected delivery links/blockers, actual evaluation evidence and limits, learning/revisit conditions, confirmed/unknown effects and exact pending actions/authorization. Keep proposed, recorded, maintainer-accepted and implemented stages distinct. Prepare task evidence locally when its publication is not authorized.

Use the [ADR scenarios](../../../docs/agent-workflow-scenarios.md#adr-skill-cases) for isolated behavioral verification. Validate metadata, routing, relative references and actual root/nested host discovery separately. Simulated operations do not prove live YouTrack integration; CRU-18 retains the integrated rehearsal.
