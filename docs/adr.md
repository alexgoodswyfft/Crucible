# Architecture decision records

Crucible records consequential architectural decisions as `ADR` issues in YouTrack project `CRU`. Open an ADR when a choice changes a project boundary, public contract, dependency, deployment model, or operational constraint that future contributors will need to understand. Record routine implementation choices on the delivery task.

## Lifecycle

1. **Propose (`Submitted`).** Give the ADR a title that names the decision. Describe the problem, constraints, viable alternatives, and recommendation. Link the work the proposal affects.
2. **Review (`To be discussed`).** Have a maintainer review the trade-offs, expected consequences, and conditions that would justify revisiting the choice.
3. **Decide.** Record the outcome, date, and reviewer in the ADR. Use `Fixed` for an accepted decision and `Won't fix` for a declined proposal. Track implementation and verification on the linked delivery issues. Closing an accepted ADR means the decision was made.
4. **Supersede (`Obsolete`).** If a new decision replaces an accepted ADR, link both records using `relates to`, name the replacement in the old record and its predecessor in the new one, and mark the old ADR `Obsolete` once the replacement is accepted.

## Link decisions to delivery work

- Use `relates to` between an ADR and the Epic, Feature, or Task it informs. Use this link for work that implements an already accepted decision.
- If delivery work needs an unresolved decision, set the **delivery issue** to `depends on` the **ADR**. The ADR then appears as `is required for` the delivery issue. Reassess the affected scope if the proposal is declined.

## Issue template

Use the Crucible ADR template in YouTrack or paste these headings into a new issue of type `ADR`.

| Section | What to record |
| --- | --- |
| Context | The problem, current constraints, and why a decision is needed now. |
| Alternatives | Viable options and the trade-offs relevant to Crucible. |
| Rationale | The recommendation or outcome, why it fits, and the reviewer and date once decided. |
| Consequences | Expected benefits, costs, risks, and implications for production use and maintenance. |
| Learning | What the evaluation or verification taught us and the evidence behind it. |
| Revisit Criteria | Specific events, thresholds, or new evidence that would justify reconsidering the decision. |
