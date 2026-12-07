# Crucible — Project Overview

## Vision

Crucible is a lightweight, CLI-driven Internal Developer Platform (IDP) that provides developers with a standardized, self-service interface for creating, provisioning, deploying and managing applications and their supporting infrastructure.

The project is primarily a platform engineering learning environment and portfolio project, but should be designed around real-world platform engineering principles rather than as a collection of demonstration scripts.

The fundamental premise is that developers should declare what they need, while Crucible handles how it is provisioned.

## Objectives

- Learn Pulumi and its Automation API as an alternative to Terraform, with which I already have significant professional experience.
- Develop practical experience with Docker, container networking, storage and application lifecycle management.
- Explore golden paths, reusable infrastructure components and standardized application templates.
- Build a developer self-service platform that abstracts infrastructure complexity.
- Practice infrastructure testing, observability, governance, secrets management and cost controls.
- Eventually explore Kubernetes, Helm, cloud infrastructure and AI-agent integration.
- Build something that demonstrates meaningful Senior/Staff Platform Engineering competencies.

## Developer Experience

Crucible should provide a simple, discoverable CLI through which developers can scaffold applications and manage their infrastructure without directly interacting with Pulumi, Docker or cloud provider tooling.

Example commands:

```bash
crucible init
crucible doctor

crucible templates list
crucible templates describe dotnet-api

crucible create orders-api --template dotnet-api

crucible plan orders-api --env local
crucible up orders-api --env local
crucible status orders-api
crucible logs orders-api
crucible down orders-api --env local
```

Eventually, the same interface should support alternative deployment targets:

```bash
crucible up orders-api --env local
crucible up orders-api --env kubernetes-local
crucible up orders-api --env azure-dev
crucible up orders-api --env aws-dev
```

The CLI should support both interactive workflows for developers and deterministic, non-interactive workflows for CI/CD pipelines and AI agents.

## Technology Stack

| Component | Technology |
|---|---|
| Runtime | .NET 10 LTS |
| CLI framework | Spectre.Console / Spectre.Console.Cli |
| Infrastructure as Code | Pulumi |
| Infrastructure orchestration | Pulumi Automation API |
| Container runtime | Docker |
| Application scaffolding | .NET Template Engine or equivalent |
| Declarative configuration | YAML |
| Configuration validation | JSON Schema |
| Testing | xUnit v3 / Microsoft Testing Platform |
| CI/CD | GitHub Actions |
| Observability | OpenTelemetry |
| Cloud providers (future) | Azure and AWS |
| Container orchestration (future) | Kubernetes / Helm |
| AI-agent integration (future) | MCP |

Technology choices beyond the core stack should be evaluated and justified during planning rather than adopted prematurely.

## Architectural Direction

Crucible should maintain a separation of concerns between:

- **Presentation:** Spectre.Console commands, prompts, progress indicators and formatted output.
- **Application orchestration:** Service creation, configuration validation, deployment workflows and lifecycle management.
- **Infrastructure provisioning:** Pulumi Automation API, stacks, providers and reusable ComponentResources.
- **Application templating:** Discoverable, versioned golden path templates.
- **Configuration:** Declarative service manifests and environment-specific configuration.
- **Governance:** Policies, resource constraints, approvals and security controls.

The core application logic should be independent of Spectre.Console so that additional interfaces, such as a REST API or MCP server, can be introduced later without duplicating business logic.

Favor a modular monolith. Avoid unnecessary architectural complexity, speculative abstractions and independently deployed platform services.

## Golden Path Templates

Crucible should eventually provide a catalog of standardized service templates.

Potential templates include:

- ASP.NET Core Web API
- .NET background worker
- Generic containerized application
- Web frontend
- API gateway
- Scheduled job
- Azure Function
- AWS Lambda

Supporting infrastructure components may include:

- PostgreSQL
- Redis
- Object storage
- Message queues
- Container networking
- Ingress and reverse proxies
- Secrets management
- Observability infrastructure

Templates should eventually incorporate application scaffolding, infrastructure requirements, Dockerfiles, health checks, structured logging, testing and CI/CD configuration.

Application templates and infrastructure components should be independently composable where appropriate.

## Declarative Service Configuration

Applications should have a versioned service manifest that describes their infrastructure requirements.

Illustrative example:

```yaml
apiVersion: crucible/v1
kind: Service

metadata:
  name: orders-api

spec:
  template: dotnet-api

  container:
    dockerfile: Dockerfile
    port: 8080
    cpu: 0.25
    memory: 512Mi

  health:
    path: /health

  dependencies:
    - type: postgres
    - type: redis

  ingress:
    enabled: true

  telemetry:
    enabled: true
```

The exact schema is not finalized. Its purpose is to express developer intent independently of provider-specific implementation details.

Crucible should validate the manifest and translate it into appropriate Pulumi resources for the selected deployment target.

Provider-specific capabilities and limitations should be explicit. Do not assume that every service or configuration option can be implemented identically across deployment targets.

## Infrastructure Lifecycle

Crucible should eventually support:

- Infrastructure previews before deployment.
- Idempotent provisioning.
- Isolated deployment state.
- Environment-specific configuration.
- Resource dependency management.
- Deployment health verification.
- Infrastructure drift detection.
- Configuration updates.
- Application image builds and updates.
- Reliable teardown.
- Explicit persistent-data retention policies.
- Failure recovery and actionable diagnostics.

Pulumi state should initially use a local backend, with deployments isolated by service and environment.

Crucible should not require a paid Pulumi Cloud subscription.

## Local-First and Cost Constraints

A primary project constraint is the ability to develop and exercise the platform without incurring cloud infrastructure costs.

The initial deployment target should be local Docker infrastructure provisioned through Pulumi.

Future local deployment capabilities may include:

- Multi-container application environments.
- Local databases and caches.
- Local API gateways.
- Local Kubernetes clusters using kind or k3d.
- Cloud service emulators such as Azurite or LocalStack, subject to availability and licensing.

Real cloud deployments should be optional and explicitly enabled.

Future cloud cost safeguards should include resource size restrictions, approved SKUs, expiration policies, infrastructure previews, deployment approvals and automated cleanup.

Local development must not require cloud credentials, paid subscriptions or active cloud resources.

## Testing and Quality

Infrastructure should be treated as production software and held to appropriate engineering standards.

Potential testing layers include:

- Unit tests for application orchestration.
- Unit tests for manifest parsing and validation.
- CLI command tests.
- Pulumi resource tests using mocked providers.
- Integration tests provisioning real local Docker resources.
- End-to-end tests exercising complete service lifecycles.
- Failure and recovery scenarios.
- Idempotency and resource cleanup verification.

Infrastructure tests should verify actual behavior rather than merely asserting that provisioning commands completed successfully.

## Future AI Integration

Crucible should eventually be consumable by AI agents through structured, predictable interfaces.

A future MCP server could expose capabilities such as:

- Discover available templates.
- Describe template requirements.
- Scaffold applications.
- Validate service manifests.
- Preview infrastructure changes.
- Deploy applications.
- Inspect deployment status.
- Retrieve application logs.
- Destroy infrastructure.

AI agents should consume approved golden paths and platform guardrails rather than receive unrestricted access to infrastructure providers.

AI integration is not an MVP requirement. However, the architecture should avoid unnecessarily preventing it.

## MVP

The initial milestone should be deliberately narrow:

1. A functional Spectre.Console-based CLI.
2. A single ASP.NET Core API golden path template.
3. A declarative service manifest.
4. A reusable Pulumi Docker infrastructure component.
5. Local Pulumi state management.
6. Application image building and container provisioning.
7. Deployment health verification.
8. Reliable infrastructure teardown.
9. Automated tests and basic CI validation.

The desired end-to-end experience is:

```bash
crucible create orders-api --template dotnet-api
crucible up orders-api --env local
crucible status orders-api
crucible down orders-api --env local
```

A developer should be able to scaffold, deploy, access and destroy an application without manually invoking Docker or Pulumi commands.

## Non-Goals

The initial implementation should not include:

- A web-based developer portal.
- Backstage integration.
- Production-grade multi-tenancy.
- Multiple IaC engines.
- Multi-cloud parity.
- Kubernetes as a mandatory dependency.
- Custom container orchestration.
- A custom IaC engine.
- A custom application templating engine unless existing tooling proves insufficient.
- AI-generated infrastructure.
- Always-running platform services.
- Paid cloud dependencies.

## Planning Instructions

Do not begin implementation yet.

First, review the project vision and identify architectural decisions, technical risks, prerequisites, dependencies and unresolved questions.

Produce a phased implementation plan that incrementally evolves Crucible from a minimal local provisioning tool into a more capable internal developer platform.

Break each phase into small, independently verifiable work items suitable for completion within individual Codex usage windows.

Each work item should include:

- Title and objective.
- Technical context.
- Scope.
- Explicit out-of-scope items.
- Dependencies.
- Implementation requirements.
- Testing requirements.
- Acceptance criteria.
- Definition of done.

Each phase should have an explicit exit gate demonstrating that its intended capabilities work end-to-end.

Identify architectural decisions that warrant ADRs before implementation begins. Distinguish foundational decisions from those that can safely be deferred.

Prioritize vertical slices that deliver working functionality over large horizontal phases that create abstractions without usable features.

Avoid overengineering. This is a platform engineering learning project, not an attempt to build an enterprise platform on day one.

Where practical, identify the platform engineering concepts and technologies being exercised by each phase so that the plan serves as both an implementation roadmap and a structured learning curriculum.