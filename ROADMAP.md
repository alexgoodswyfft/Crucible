# Crucible Roadmap

Crucible is a local-first, CLI-driven internal developer platform and platform engineering learning project. See [the project overview](crucible-plan.md) for the vision, constraints and intended developer experience.

## Milestones

| Milestone | Capability | Exit gate |
| --- | --- | --- |
| M0 — Engineering bootstrap | Establish the repository, engineering standards, agent workflows and CI quality gates. | One scoped YouTrack task can be planned, implemented, tested, reviewed and merged through the agreed workflow. |
| M1 — First golden path | Scaffold a runnable ASP.NET Core API through the CLI and validate its declarative service manifest. | A developer can initialize a workspace, discover templates and create a buildable, tested API. |
| M2 — Local provisioning | Use Pulumi Automation API to preview, deploy and destroy Docker infrastructure. | A scaffolded API is accessible locally and teardown removes its owned resources without cloud credentials. |
| M3 — Reliable lifecycle (MVP) | Health, status, logs, reconciliation, recovery and automated lifecycle tests. | A clean machine can scaffold, preview, deploy, verify, update and destroy an API through Crucible alone. |
| M4 — Composable platform | Add supporting services, networking, storage, secrets and observability. | A manifest can declare application dependencies that are provisioned, connected and cleaned up according to explicit retention policies. |
| M5 — Cloud and governance | Add an opt-in Azure deployment target, access controls and cost guardrails. | A service can be previewed and deployed to Azure only with explicit authorization and approved resource constraints. |
| M6 — Platform expansion | Explore local Kubernetes, further cloud targets, CLI distribution and an MCP interface. | Each selected capability has its own approved exit gate and respects the platform's existing contracts. |

M1–M3 constitute the MVP. M4–M6 are directional and should be refined using lessons from earlier milestones; they are not commitments to implement every listed capability.

## Planning and delivery

- YouTrack project `CRU` is the source of truth for detailed work, dependencies, acceptance criteria and architectural decisions.
- Epics describe major capabilities; Features describe independently deliverable functionality; Tasks are independently verifiable, session-sized implementation units; ADRs record consequential architectural decisions.
- Only M0 is manually seeded. After M0, use the approved planning workflow to refine and create subsequent milestones in YouTrack; obtain approval before creating issues.
- Keep this roadmap strategic rather than duplicating the detailed backlog.
- Prioritize vertical slices, local-first execution and evidence of actual infrastructure behavior. Avoid speculative abstractions, paid cloud dependencies and unrequested scope expansion.
- Every implementation task includes testing, verification and a brief learning debrief. Significant decisions explain alternatives, trade-offs, production implications and revisit criteria through linked ADRs.

## M0 bootstrap scope

Establish the .NET 10 solution and test foundation, repository conventions, scoped agent instructions, reusable planning/implementation/PR/review/ADR skills, automated build/test/lint checks, and a verified ticket-to-merge workflow. The detailed M0 backlog lives in YouTrack. No product implementation is required to exit M0.
