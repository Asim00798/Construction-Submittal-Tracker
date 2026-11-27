# Architecture Decision Records — Construction Submittal Tracker

This folder contains the Architecture Decision Records (ADRs) for the Construction Submittal Tracker. Each ADR records one architectural decision: the context that forced it, the decision itself, the alternatives that were rejected, the consequences, and the conditions under which it should be revisited.

All 18 ADRs are currently **Accepted** and share the **Architecture** decision type.

---

## How to Read These Records

- **Start with ADR-0001.** It sets the layering and dependency rules that most other decisions build on.
- **Each ADR is self-contained.** The `Related` line at the top of each file lists the ADRs it depends on or refines.
- **Revisit conditions are explicit.** The "Revisit When" section of each ADR lists the conditions that should prompt reconsidering the decision.
- **Scope lines are precise.** Each ADR states what it decides and, where useful, what it deliberately does not decide.

---

## Index

| ADR | Title | Date | Scope |
|---|---|---|---|
| [0001](ADR-0001_Layered_Architecture_with_Domain-Centric_Dependency_Flow.md) | Layered Architecture with Domain-Centric Dependency Flow | 2026-11-09 | Dependency direction and layer boundaries |
| [0002](ADR-0002___Unified_Domain_and_Persistence_Model.md) | Unified Domain and Persistence Model | 2026-11-12 | Whether domain and persistence entities are the same classes |
| [0003](ADR-0003___Repository_Pattern_and_Unit_of_Work_Behind_Application-Owned_Abstractions.md) | Repository Pattern and Unit of Work Behind Application-Owned Abstractions | 2026-11-12 | How Application accesses persistence; where the DbContext lives |
| [0004](ADR-0004___Feature-Based_Application_Services__No_CQRS__No_MediatR__No_AutoMapper_.md) | Feature-Based Application Services (No CQRS, No MediatR, No AutoMapper) | 2026-11-12 (amended 2026-12-01) | How Application operations are organized, dispatched, and shaped |
| [0005](ADR-0005___Business_User_Role_as_the_Authoritative_Role_Source.md) | Business User Role as the Authoritative Role Source | 2026-11-12 | Where a user's authoritative role lives and how authorization reads it |
| [0006](ADR-0006___Cookie-Based_Authentication_with_ASP_NET_Core_Identity__Not_JWT_.md) | Cookie-Based Authentication with ASP.NET Core Identity (Not JWT) | 2026-11-12 | Authentication mechanism and how the principal is carried between requests |
| [0007](ADR-0007___File_Storage_Behind_an_Application-Owned_Abstraction.md) | File Storage Behind an Application-Owned Abstraction | 2026-11-12 | Storage contract location and default implementation |
| [0008](ADR-0008___Synchronous_Request-Bound_Execution__No_Background_Jobs__No_Message_Queues_.md) | Synchronous Request-Bound Execution (No Background Jobs, No Message Queues) | 2026-11-12 | Where work runs and what deferred execution mechanisms exist |
| [0009](ADR-0009___Single-Tenant_Deployment_per_Organization.md) | Single-Tenant Deployment per Organization | 2026-11-12 | One deployment per customer organization versus multi-tenant |
| [0010](ADR-0010___No_External_Business_Integrations_in_v1.md) | No External Business Integrations in v1 | 2026-11-12 | Which external business systems the application communicates with |
| [0011](ADR-0011_Audit_Records_Created_Inside_Domain_Methods.md) | Audit Records Created Inside Domain Methods | 2026-11-12 | Who creates domain audit records and where |
| [0012](ADR-0012___Guid_User_Identifiers_Throughout_the_Application.md) | Guid User Identifiers Throughout the Application | 2026-11-12 (amended 2026-11-16) | Identifier type for users across all layers |
| [0013](ADR-0013___Modular_Monolith_with_Namespace-Based_Modules.md) | Modular Monolith with Namespace-Based Modules | 2026-11-12 | Horizontal decomposition into modules and how it is enforced |
| [0014](ADR-0014___Shared_Database_with_Cross-Module_Foreign_Keys.md) | Shared Database with Cross-Module Foreign Keys | 2026-11-12 | Single shared schema versus separate schemas or databases |
| [0015](ADR-0015___Server-Rendered_MVC_with_Razor_Views__No_SPA__No_Blazor__.md) | Server-Rendered MVC with Razor Views (No SPA, No Blazor) | 2026-11-12 | UI delivery model |
| [0016](ADR-0016_Audit-Payload_Associations_Modeled_as_Domain_Entities.md) | Audit-Payload Associations Modeled as Domain Entities | 2026-11-16 | Modeling associations that carry business-meaningful audit data |
| [0017](ADR-0017_Large_Aggregate_Organization___Partial_Classes_by_Concern__No_Behavior_Extraction.md) | Large Aggregate Organization: Partial Classes by Concern, No Behavior Extraction | 2026-11-19 | Organizing a large aggregate root across files |
| [0018](ADR-0018_Exceptions_over_Result_Pattern.md) | Exceptions over Result Pattern for Error Handling | 2026-12-01 | How the application signals and propagates operation failures |

---

## Decisions at a Glance

### Structure and Layering

- **ADR-0001** — Four layers (Presentation, Application, Domain, Infrastructure) with inward-pointing dependencies, so the Domain depends on nothing.
- **ADR-0013** — A modular monolith: one deployable unit organized into business-capability modules, with public surfaces enforced by architecture tests.
- **ADR-0017** — Large aggregate roots are split into partial classes by concern. Behavior is not extracted into helper services.

### Domain and Persistence

- **ADR-0002** — One class per concept. Domain entities double as persistence entities, with all EF Core mapping kept in Infrastructure.
- **ADR-0003** — Application owns the persistence contracts (repositories, unit of work). Infrastructure implements them, and the DbContext lives in Infrastructure.
- **ADR-0011** — Audit records are created inside the domain method that performs the state change, never in the Application layer.
- **ADR-0016** — An association that carries audit payload (such as who authorized it and when) is a domain entity, not a pure join table.
- **ADR-0014** — One shared database schema for all modules, with real foreign keys across module boundaries.

### Application Services and Data

- **ADR-0004** — One service per module, containing write operations only. Reads are served by query contracts injected directly into controllers. No CQRS, no MediatR, no AutoMapper.
- **ADR-0012** — Users are identified by `Guid` throughout, from the Identity store through the domain and every layer above it.
- **ADR-0018** — Failures are signaled by exceptions, not by `Result<T>`. Domain and Application propagate exceptions, and one Web-layer handler maps them to HTTP status codes.

### Security and Identity

- **ADR-0005** — The business `User.Role` property is the only authoritative role source. ASP.NET Core Identity roles are not used.
- **ADR-0006** — Cookie-based authentication through ASP.NET Core Identity. No JWT.

### Infrastructure and Operations

- **ADR-0007** — File storage sits behind an Application-owned abstraction. The default implementation uses the local filesystem.
- **ADR-0008** — All work runs synchronously inside the HTTP request. No background jobs, message queues, or outbox.
- **ADR-0009** — Single-tenant deployment: one deployment and one database per customer organization.
- **ADR-0010** — No external business integrations in v1. The application is self-contained.
- **ADR-0015** — Server-rendered MVC with Razor Views. No SPA and no Blazor.

---

## Related Decisions

These links are taken from the `Related` line in each ADR.

| ADR | Related ADRs |
|---|---|
| 0002 | 0001, 0003, 0004 |
| 0003 | 0001, 0002, 0004, 0012 |
| 0004 | 0001, 0003, 0013 |
| 0005 | 0001, 0006 |
| 0006 | 0005, 0012 |
| 0007 | 0001, 0003 |
| 0008 | 0004, 0010 |
| 0009 | 0005, 0006, 0010 |
| 0010 | 0006, 0007, 0008, 0009 |
| 0011 | 0001, 0002, 0004 |
| 0012 | 0002, 0003, 0005, 0006 |
| 0013 | 0001, 0003, 0004 |
| 0014 | 0002, 0003, 0009, 0013 |
| 0015 | 0001, 0004, 0006 |
| 0016 | 0001, 0002, 0003, 0011, 0013, 0014 |
| 0017 | 0001, 0011, 0016 |
| 0018 | 0001, 0004, 0005 |

---

## Conventions

- **Filenames** follow `ADR-NNNN_Title.md`. Some filenames contain repeated underscores or hyphens, which come from the original document titles.
- **Status:** all 18 records are `Accepted`.
- **Decision type:** `Architecture` for all records.
- **Dates** are shown as `YYYY-MM-DD`.
- **Source documents** are Word files (`.docx`) converted to Markdown. The text is unchanged. Section headings were normalized.

---

*Last updated: 2026-12-01*
