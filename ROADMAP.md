# Crucible Roadmap

Crucible is a local-first, CLI-driven internal developer platform in early development. See the [README](README.md) for the project introduction and development setup.

## Milestones

| Milestone | Capability | Exit gate |
| --- | --- | --- |
| [M0 - Engineering bootstrap](#m0-bootstrap-scope) | Establish the repository, engineering standards, agent workflows and CI quality gates. | One scoped task goes from planning and implementation through local verification, PR review, required CI checks and merge, with traceability to YouTrack. The planning workflow can propose the next milestone without writing to YouTrack. |
| M1 — First golden path | Scaffold a runnable ASP.NET Core API through the CLI and validate its declarative service manifest. | A developer can initialize a workspace, discover templates and create a buildable, tested API. |
| M2 — Local provisioning | Use Pulumi Automation API to preview, deploy and destroy Docker infrastructure. | A scaffolded API is accessible locally and teardown removes its owned resources without cloud credentials. |
| M3 — Reliable lifecycle (MVP) | Health, status, logs, reconciliation, recovery and automated lifecycle tests. | A clean machine can scaffold, preview, deploy, verify, update and destroy an API through Crucible alone. |
| M4 — Composable platform | Add supporting services, networking, storage, secrets and observability. | A manifest can declare application dependencies that are provisioned, connected and cleaned up according to explicit retention policies. |
| M5 — Cloud and governance | Add an opt-in Azure deployment target, access controls and cost guardrails. | A service can be previewed and deployed to Azure only with explicit authorization and approved resource constraints. |
| M6 - Platform expansion | Explore local Kubernetes, further cloud targets, CLI distribution and an MCP interface. | Each selected capability demonstrates its approved end-to-end scenario and preserves the platform's existing contracts. |

M1-M3 constitute the MVP. M4-M6 describe possible directions. Refine their scope and exit gates using evidence from earlier milestones.

## Planning and delivery

The Crucible maintainers own this roadmap. Update it through a reviewed pull request when a milestone's scope, sequence or exit gate changes.

YouTrack project `CRU` is the source of truth for the detailed backlog, status, dependencies, acceptance criteria, verification evidence and architecture decisions. Maintainers can find the M0 epic under `CRU-1`.

| Issue type | Purpose |
| --- | --- |
| Epic | Groups the Features that deliver a milestone or major capability. |
| Feature | Defines an independently deliverable outcome within an Epic and groups its Tasks. |
| Task | Defines a session-sized implementation step. State its objective, scope, dependencies, and testable acceptance criteria. Record results and a brief learning debrief on the Task. |
| ADR | Records a consequential architectural decision. Link it to the affected work and record alternatives, trade-offs, production implications and revisit criteria. |

M0 was seeded manually. After M0, use the approved planning workflow to propose the next milestone's YouTrack issues and obtain approval before creating them. Prioritize vertical slices, local-first execution and evidence of actual infrastructure behavior.

## M0 bootstrap scope

Establish the .NET 10 solution and test foundation, repository conventions, scoped agent instructions, reusable planning, implementation, PR, review and ADR skills, automated build, test and lint checks, and a verified ticket-to-merge workflow. M0 closes when the engineering workflow is verified. Product implementation starts in M1.
