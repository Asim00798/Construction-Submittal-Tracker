# Construction Submittal Tracker

## Architecture Design Document

---

| Document Information | Details |
|---|---|
| **Document Type** | Architecture Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 2.1 |
| **Status** | Initial Specification |
| **Aligned With** | Data Model v1.1, Domain Model v1.1, TRD v1.3 |
| **Platform** | ASP.NET Core MVC (.NET 8 LTS), SQL Server |
| **Audience** | Development team, architects, QA |

---

## Table of Contents

1. [Document Overview](#1-document-overview)
2. [Architectural Overview](#2-architectural-overview)
3. [Application Layers and Boundaries](#3-application-layers-and-boundaries)
4. [Dependency Direction](#4-dependency-direction)
5. [Data Access Strategy](#5-data-access-strategy)
6. [Authentication and Authorization](#6-authentication-and-authorization)
7. [Cross-Cutting Concerns](#7-cross-cutting-concerns)
8. [External Integrations](#8-external-integrations)
9. [Presentation Layer](#9-presentation-layer)
10. [Application Layer](#10-application-layer)
11. [Domain Layer](#11-domain-layer)
12. [Infrastructure Layer](#12-infrastructure-layer)
13. [Deployment Architecture](#13-deployment-architecture)
14. [Quality Attributes](#14-quality-attributes)
15. [Conclusion](#15-conclusion)

---

## 1. Document Overview

---

### 1.1 Purpose

This document defines the architectural design of the Construction Submittal Tracker. It establishes the system's structural design — the layering, module decomposition, layer responsibilities, dependency rules, persistence ownership, authentication and authorization approach, and cross-cutting concern placement.

It translates the requirements (TRD v1.3), the domain behavior (Domain Model v1.1), and the persistence structure (Data Model v1.1) into an implementable code organization.

---

### 1.2 Scope

**In scope:**

- Architectural style (layered + modular monolith), principles, and drivers.
- Application layers, module decomposition, boundaries, and dependency direction.
- Persistence abstraction ownership and implementation responsibility.
- Authentication, authorization, and security boundaries.
- Cross-cutting concern placement.
- Runtime interaction flows for core use cases.
- Deployment topology (single-tenant).
- Quality attributes.

**Out of scope:**

- Concrete interface names, method signatures, and framework configuration — Technical Design Document.
- Individual architectural decisions and rationale — ADRs.
- Test strategy and test cases — Test Strategy Document.
- Deployment procedures, CI/CD pipelines, monitoring setup — Deployment & Operations Document.
- Database schema — Data Model Document.

---

### 1.3 References

| Reference | Purpose |
|---|---|
| Data Model Document v1.1 | Persistent structure the architecture must accommodate |
| Domain Model Document v1.1 | Domain behavior, invariants, and cross-entity rules |
| Technical Requirements Document v1.3 | Platform, NFRs, security requirements, functional requirements |
| Business Model v1.9 | Business context (deployment model, roles, scope boundaries) |

Where this document appears to contradict any of the above, the upstream document wins.

---

### 1.4 Audience

- **Developers** — will build against this document, with concrete interface and class designs provided by the Technical Design Document.
- **QA** — will verify architectural constraints are honored.
- **Reviewers** — will evaluate whether the architecture addresses the requirements, domain model, and data model.

---

## 2. Architectural Overview

---

### 2.1 Architectural Style

Layered Architecture with Domain-centric dependency flow and dependency inversion for persistence, organized as a Modular Monolith.

Two orthogonal structural choices combine:

- **Layering (vertical concern — dependency direction):** four layers with dependencies pointing inward toward the Domain. The Application layer owns persistence contracts; the Infrastructure layer provides their implementations. Dependencies between Application and Infrastructure are inverted — Infrastructure depends on Application (to implement its contracts), never the reverse.
- **Modular Monolith (horizontal concern — capability decomposition):** code within each layer is grouped into capability-aligned modules with explicit public/internal boundaries.

Both apply simultaneously. Modules are logical units within each layer, not separate projects or separate services. The application remains a single deployable unit with a shared database.

**Layers:**

- A framework-free Domain layer containing entities, value objects, and domain rules.
- An Application layer that orchestrates use cases — one service per feature — and owns the persistence contracts (repository, unit of work, query, and cross-cutting contracts such as file storage and current-user context).
- A Presentation layer (ASP.NET Core MVC) that exposes use cases to the user.
- An Infrastructure layer that implements the Application's contracts — including the DbContext and entity configurations, persistence implementations, Identity stores, and file storage.

**Modules (within each layer, per §3.7):** Submittals, Projects, Users, SpecSections, Companies, Dashboard, Common.

**Deliberate choices:**

- Persistence contracts are owned by Application and implemented by Infrastructure. The pattern (repository, unit of work, query services) and the rationale are captured in ADR-0003.
- The DbContext lives in Infrastructure, behind the contracts. Application does not reference EF Core, ASP.NET Core Identity, or any persistence technology.
- No CQRS split. Feature services contain both read and write methods.
- No MediatR, no AutoMapper.
- No DDD aggregates, domain events, or aggregate roots. Modules are a structural decomposition pattern; persistence contracts are an access pattern; neither introduces DDD tactical patterns.
- No project-per-module. Modules are namespace-based within the four projects — not separate class libraries.

---

### 2.2 Architectural Principles

| # | Principle |
|---|---|
| **AP-01** | Domain purity — no framework dependencies in the Domain layer. |
| **AP-02** | Explicit use cases — Application services expose named feature methods. |
| **AP-03** | Domain integrity — entity-level rules enforced inside the domain; cross-entity rules enforced by Application services within a transaction. |
| **AP-04** | Contract ownership — Application defines all persistence and cross-cutting contracts; Infrastructure implements them. Application does not reference any persistence technology. |
| **AP-05** | Feature-based services — one service class per feature, containing both reads and writes. |
| **AP-06** | Testability by design — Domain is unit-testable without infrastructure; Application is testable with test doubles for its contracts; Infrastructure is tested against a test database. |
| **AP-07** | Fail-fast on invalid state — domain methods throw on precondition failures. |
| **AP-08** | Request-bound execution — all business work occurs within the HTTP request lifecycle. No background jobs, no scheduled tasks, no message queues. I/O within a request is asynchronous. |
| **AP-09** | Self-contained application — no external business integrations (no email, no external APIs). Cloud hosting infrastructure is permitted and is distinct from business integrations. |
| **AP-10** | Module boundaries — code is horizontally decomposed into capability-aligned modules within each layer. Modules expose a public surface and hide internal types. Cross-module access follows the rules in §3.7 and is enforced by internal visibility plus architecture tests. |
| **AP-11** | Dependency inversion for persistence — Application depends only on Domain and on its own contracts. Infrastructure depends on Application and Domain to provide implementations. No Application-to-Infrastructure dependency. |

---

### 2.3 Architectural Drivers

| # | Driver | Source | Architectural response |
|---|---|---|---|
| **AD-01** | Rich domain model | Domain Model §2.2 | Domain layer with entity-owned behavior |
| **AD-02** | Cross-entity rules | Domain Model §6.1 | Application layer coordinates within a transaction |
| **AD-03** | Persistence-agnostic domain | Domain Model §2.2 | Domain has no persistence reference; entity mapping configured in Infrastructure |
| **AD-04** | Single-tenant deployment | BM §11.3, Data Model §1.2 | No tenant isolation layer |
| **AD-05** | Four roles, one per user, project membership | BM §7, RD §3.1 | Business role is authoritative; Identity is authentication only |
| **AD-06** | In-app reminders | BM §8.1, RD TR-FR-061, TR-FR-074 | Dashboard query at request time; no delivery channel |
| **AD-07** | Concurrency via row versioning | Data Model EX-06 | Optimistic concurrency per row; multi-row invariants enforced in Application layer |
| **AD-08** | Audit append-only tables | Data Model EX-05 | Audit rows created by Domain; no update/delete |
| **AD-09** | File storage | RD §4.4, Data Model §3.2 | File-storage contract owned by Application; implementation in Infrastructure |
| **AD-10** | Identity for authentication | RD §2.4 | Identity store in Infrastructure; business user entity linked 1:1; roles NOT stored in Identity |
| **AD-11** | Request-bound async execution | RD NFR-001 | All business operations occur within HTTP request; no background workers |
| **AD-12** | Cloud infrastructure vs. business integrations | RD §7.1 | No external business integrations; cloud hosting services are deployment concerns |
| **AD-13** | Explicit module boundaries | Project design decisions | Namespace-based modules with public/internal surfaces and architecture-test enforcement (§3.7) |
| **AD-14** | Persistence contract ownership | Project design decisions | Application defines persistence contracts; Infrastructure implements them (§5) |
| **AD-15** | Testability without EF Core | Project design decisions | Application testable with test doubles; no dependency on EF Core for Application tests |

---

### 2.4 System Context

Single web application accessed by the tenant organization's staff — the staff of the general contractor, which is the tenant. External parties (subcontractors, suppliers, architects, engineers, owners) are data records, not users.

```text
┌────────────────────────────────────────────────────────────┐
│                    Tenant Organization                     │
│   ┌──────────────┐                                         │
│   │   Browser    │  (tenant / GC staff only)               │
│   └──────┬───────┘                                         │
│          │ HTTPS                                           │
│          ▼                                                 │
│   ┌──────────────────────────────────────────────┐         │
│   │      ASP.NET Core MVC Web Application        │         │
│   │  (single process, four layers, six modules)  │         │
│   └──────┬───────────────────────────┬───────────┘         │
│          │                           │                     │
│          ▼                           ▼                     │
│   ┌──────────────┐           ┌──────────────────┐          │
│   │  SQL Server  │           │  File Storage    │          │
│   │  (Database)  │           │  (persistent)    │          │
│   └──────────────┘           └──────────────────┘          │
└────────────────────────────────────────────────────────────┘
```

**Business integrations:** None in v1. No email delivery, no external APIs, no message queues.

**Hosting infrastructure:** The application may be hosted on IIS or Azure App Service. Cloud hosting services (secret storage, blob storage, observability) are deployment concerns, not business integrations. See §13.

**Authentication boundary:** ASP.NET Core Identity users are the only principals. No federated identity, no SSO, no external OAuth.

---

### 2.5 High-Level Component Diagram

```text
┌──────────────────────────────────────────────────────────────────┐
│                        Presentation Layer                        │
│  ASP.NET Core MVC — Controllers, Razor Views, View Models        │
│  Authentication Middleware, Authorization Filters                │
│  (Controllers access Application services ONLY)                  │
└───────────────────────────┬──────────────────────────────────────┘
                            │ (depends on)
                            ▼
┌──────────────────────────────────────────────────────────────────┐
│                        Application Layer                         │
│  Feature Services, DTOs, Cross-Entity Orchestration              │
│  Persistence and Cross-Cutting Contracts                         │
│  (NO framework dependencies; NO reference to Infrastructure)     │
└───────────────────────────┬──────────────────────────────────────┘
                            │ (depends on)
                            ▼
┌──────────────────────────────────────────────────────────────────┐
│                          Domain Layer                            │
│  Entities, Value Objects, Enumerations, Invariants               │
│  State Machine, Domain Exceptions                                │
│  (NO framework dependencies)                                     │
└───────────────────────────▲──────────────────────────────────────┘
                            │ (depends on Application + Domain)
                            │ (implements Application's contracts)
                            │
┌───────────────────────────┴──────────────────────────────────────┐
│                      Infrastructure Layer                        │
│  DbContext + Entity Configurations + Migrations                  │
│  Persistence Implementations                                     │
│  Identity, File Storage Implementations                          │
│  (implements Application's contracts; NOT referenced by          │
│   Application)                                                   │
└──────────────────────────────────────────────────────────────────┘
```

**Reading the diagram:**

- Presentation depends on Application (for services) and Infrastructure (only in the composition root for DI registration).
- Application depends on Domain and on its own contracts. It does not depend on Infrastructure and does not depend on any persistence technology.
- Infrastructure depends on Application and Domain — it implements the Application's contracts.
- Domain depends on nothing.
- No circular dependencies.

---

## 3. Application Layers and Boundaries

---

### 3.1 Layer Inventory

| Layer | Project | Purpose |
|---|---|---|
| **Presentation** | SubmittalTracker.Web | ASP.NET Core MVC — controllers, views, view models, DI composition root |
| **Application** | SubmittalTracker.Application | Feature services, DTOs, persistence contracts, cross-entity orchestration |
| **Domain** | SubmittalTracker.Domain | Entities, value objects, enumerations, invariants — framework-free |
| **Infrastructure** | SubmittalTracker.Infrastructure | Persistence implementation, Identity, file storage, composition root |

---

### 3.2 Layer Responsibilities

#### Presentation Layer

- Handle HTTP requests and responses.
- Perform model binding and validation (input format).
- Translate view models to/from application DTOs.
- Render Razor views.
- Enforce authentication and authorization.
- Configure the DI container and wire Infrastructure into the composition root.

**Does not:** contain business logic, access persistence directly, or coordinate transactions.

#### Application Layer

- Implement use cases as methods on feature services.
- Own the persistence and cross-cutting contracts — the repository, unit-of-work, query, file-storage, current-user, and user-provisioning contracts.
- Coordinate across multiple domain entities within a transaction (through the unit-of-work contract).
- Enforce cross-entity rules before calling domain methods.
- Load and persist through persistence contracts.
- Map between domain entities and DTOs.

**Does not:** contain entity-level rules (those live in Domain), render UI, reference Infrastructure, or reference any persistence technology.

#### Domain Layer

- Define entities, value objects, enumerations.
- Encapsulate entity behavior via named methods.
- Enforce entity-level invariants.
- Define state transitions and audit record creation (inside the entity).
- Define domain exceptions.
- Zero framework dependencies.

**Does not:** know about persistence, HTTP, or Application services.

#### Infrastructure Layer

- Own the DbContext, entity configurations, and migrations.
- Implement the persistence contracts defined by Application.
- Configure ASP.NET Core Identity stores; implement user provisioning and current-user contracts.
- Implement file storage.
- Provide the composition-root extension method that wires everything into the DI container.

**Does not:** contain business logic, expose its internal types to Application, or reference Presentation.

---

### 3.3 Layer Boundaries

| Boundary | Enforcement |
|---|---|
| Presentation ↛ persistence | Presentation has no direct reference to persistence contracts, the DbContext, or Infrastructure types (except in the composition root). Controllers use Application services only. |
| Application ↛ Infrastructure | SubmittalTracker.Application has no project reference to SubmittalTracker.Infrastructure. |
| Application ↛ persistence frameworks | SubmittalTracker.Application does not reference any persistence-framework package. It depends only on Domain and cross-cutting abstractions from the .NET base libraries. |
| Infrastructure ↛ Presentation | SubmittalTracker.Infrastructure has no reference to SubmittalTracker.Web. |
| Domain ↛ Everything | SubmittalTracker.Domain has no project references and no framework packages. |

---

### 3.4 What Belongs in Each Layer

| Concern | Layer |
|---|---|
| Controllers, Razor views, view models, MVC filters, DI composition | Presentation |
| Feature services, DTOs, cross-entity rule enforcement, persistence and cross-cutting contracts | Application |
| Entities, value objects, enumerations, invariants, state machine, domain exceptions | Domain |
| DbContext, entity configurations, migrations, persistence implementations, Identity integration, file storage implementation, composition root | Infrastructure |

---

### 3.5 What Does Not Belong in Each Layer

| Layer | Does NOT contain |
|---|---|
| Presentation | Business rules, persistence access, cross-entity orchestration, domain logic |
| Application | Entity-level rules (stay in entity), data annotations on domain classes, HTTP concerns, references to Infrastructure, references to any persistence framework |
| Domain | Framework types, persistence types, application services |
| Infrastructure | Business logic, controllers, view models, cross-entity orchestration |

---

### 3.6 Layer Interaction Patterns

**Presentation → Application:** Controllers bind HTTP requests to typed inputs, invoke the corresponding feature service, and map the returned DTO to a view model. Controllers never access persistence — reads and writes both go through Application services.

**Application → Domain:** Services load entity graphs through persistence contracts, verify cross-entity rules (which may require reads from other modules' public persistence contracts), invoke domain methods on entities (which enforce invariants and append audit records internally), and persist the entire entity graph through the unit-of-work contract. Transaction boundaries are established and committed through the unit-of-work contract.

**Infrastructure → Application:** Infrastructure implements the Application's contracts. It never calls Application services.

**No layer calls Presentation.**

---

### 3.7 Module Organization (Modular Monolith)

In addition to the vertical layering, the application is organized as a modular monolith — the code within each layer is decomposed into capability-aligned modules with explicit public/internal boundaries.

#### 3.7.1 Module Inventory

| Module | Domain concepts | Responsibility |
|---|---|---|
| **Submittals** | Submittal, Revision, SubmittalDocument, Review, ReviewReassignment, Acknowledgement, ReturnByOverride, StatusTransition, SubmittalNumber, SubmittalType, SubmittalStatus, ReviewDecision, FileReference | Submittal lifecycle, revisions, reviews, decisions, acknowledgements, submittal-level audit records |
| **Projects** | Project, ProjectSpecSection, ProjectMembership, ProjectStatus | Project administration, spec-section selection, project membership |
| **Users** | User, UserRole, UserStatus | Business user records, user provisioning, current-user context |
| **SpecSections** | SpecSection, SpecSectionCode, EntityLifecycleStatus | Spec section catalog and lifecycle |
| **Companies** | ResponsibleCompany, CompanyType | Responsible company records and lifecycle |
| **Dashboard** | (no domain concepts — composite read) | Cross-module reminder and summary views |
| **Common** | Domain exception base; shared abstractions | Shared cross-cutting contracts (file storage) and the persistence infrastructure root |

#### 3.7.2 Module Structure — Namespace-Based

Modules are realized as namespaces within the existing four projects, not as separate class libraries.

- **Domain layer** — one namespace per module (e.g., `SubmittalTracker.Domain.Submittals`).
- **Application layer** — one namespace per module, containing the module's service, its persistence contracts, its DTOs, and module-internal helpers.
- **Infrastructure layer** — one namespace per module, containing the module's persistence implementations.
- **Presentation layer** — controllers and view-model folders aligned with module names.

The project reference graph remains four projects, not project-per-module.

#### 3.7.3 Public vs Internal Types

Each module exposes an explicit public surface and hides internal implementation types.

- **Public types** — accessible from other modules.
  - In Application: the module's service, the DTOs it returns to other modules, and any persistence contract the module intentionally exposes to other modules.
  - In Domain: entities and value objects shared across module boundaries.
  - In Infrastructure: none — Infrastructure's types are consumed only by the composition root.
- **Internal types** — accessible only within the same module.
  - In Domain: submittal-level audit entities and internal helpers.
  - In Application and Infrastructure: helper services not exposed via public surface.

Enforcement uses C# visibility (`internal`) combined with architecture tests (§3.7.5).

#### 3.7.4 Cross-Module Access Rules

1. A module may reference another module's public types.
2. A module must not reference another module's internal types.
3. Entities across modules are referenced by ID, not by object navigation.
4. Cross-module reads go through the other module's public Application-layer contracts. A module's Application service does not access another module's DbContext or its Infrastructure implementation directly.
5. Cross-module writes go through the other module's public Application service — a module does not modify another module's entities directly.
6. The Dashboard module is the sole cross-cutting read module — it composes data from multiple modules' public read contracts. It writes to no module.

#### 3.7.5 Enforcement Mechanisms

| Mechanism | What it enforces |
|---|---|
| C# `internal` visibility | Types marked `internal` cannot be referenced outside their assembly without an explicit friend-assembly declaration. |
| Namespace convention | Modules map to top-level namespaces under each layer. |
| Architecture tests | Assert concrete cross-module rules: no Application type references another module's internal types; no Application service references an Infrastructure type; no Domain entity in one module has an object-typed property pointing to another module's entity; no Application type references any persistence-framework package. |
| Code review | Structural rules (minimal public surface, no audit-record leakage through module API, no persistence types in Application). |
| Compiler warnings as errors | Enforces warning-free builds in Domain and Application. |

The set of architecture tests is defined in the Test Strategy Document.

#### 3.7.6 Why Namespace-Based Instead of Project-Per-Module

A six-module × four-layer decomposition would produce 24 class library projects — significant build and navigation overhead without proportionate benefit at this scale. Namespace-based modules with `internal` visibility and architecture tests achieve the same structural discipline at a fraction of the overhead. A module can be promoted to its own project later if a concrete need arises.

---

## 4. Dependency Direction

---

### 4.1 Dependency Rules

| Rule | Description | Enforcement |
|---|---|---|
| **DR-01** | Domain depends on nothing | No project references, no framework packages |
| **DR-02** | Application depends on Domain only | References SubmittalTracker.Domain; may reference cross-cutting abstractions from the .NET base libraries (logging, DI abstractions). No persistence-framework package. No reference to Infrastructure or Presentation. |
| **DR-03** | Infrastructure depends on Application + Domain | References Application (to implement its contracts) and Domain (for entity types). References persistence-framework packages. |
| **DR-04** | Presentation depends on Application + Infrastructure | References Application (services) and Infrastructure (only in the composition root for DI registration). |
| **DR-05** | No circular references | DAG verified. |
| **DR-06** | No framework leakage into Domain or Application | Domain has no `Microsoft.*` packages. Application has no persistence-framework packages. |
| **DR-07** | Module boundary rules | Modules may reference other modules' public types, never internal types; entities are referenced across modules by ID only; cross-module reads go through the other module's public Application contracts. |
| **DR-08** | Dependency inversion for persistence | Application defines persistence contracts; Infrastructure implements them. Never the reverse. |

---

### 4.2 Layer Dependency Diagram

```text
┌──────────────────────┐
│  SubmittalTracker    │
│       .Web           │
└──────┬─────────┬─────┘
       │         │
       │         └──────────────────────────┐
       │                                    │ (composition root only)
       ▼                                    ▼
┌──────────────────────┐         ┌───────────────────────────┐
│  SubmittalTracker    │         │  SubmittalTracker         │
│    .Application      │◄────────┤    .Infrastructure        │
│  (defines contracts) │         │  (implements contracts)   │
└──────────┬───────────┘         └──────────────┬────────────┘
           │ (references)                       │ (references)
           ▼                                    │
┌──────────────────────┐◄───────────────────────┘
│  SubmittalTracker    │
│     .Domain          │
└──────────────────────┘
```

- **Web** → Application (services) + Infrastructure (composition root only).
- **Application** → Domain.
- **Infrastructure** → Application (implements contracts) + Domain (uses entity types).
- **Domain** → nothing.

**Composition root responsibilities:** The composition root (in Presentation) is the only place that references Infrastructure. It calls Infrastructure's composition-root extension method to register the persistence implementation, Identity integration, file-storage implementation, and any other Infrastructure-provided service. Application's contracts are then available throughout the application via DI, implemented by Infrastructure.

---

### 4.3 Cross-Cutting Dependency Handling

| Concern | Contract owner | Implementation owner | Injection target |
|---|---|---|---|
| Logging | .NET base library abstraction | Built-in providers | Application services |
| File storage | Application | Infrastructure | Application services |
| Transactions | Application | Infrastructure | Application services |
| Time | .NET base library abstraction | Built-in | Application services |
| Current user | Application | Infrastructure | Application services |
| User provisioning | Application | Infrastructure | Application services |

None of these are injected into Domain entities. Cross-cutting services are passed as method parameters where a domain entity needs them.

---

### 4.4 Framework Independence Requirements

- **Domain layer:** no `Microsoft.*` packages; no third-party packages.
- **Application layer:** may reference SubmittalTracker.Domain and cross-cutting abstractions from the .NET base libraries. No persistence-framework package. No EF Core. No Identity.
- **Infrastructure layer:** references SubmittalTracker.Application, SubmittalTracker.Domain, EF Core (provider and tooling), ASP.NET Core Identity EF Core store, and any file-storage-related packages.
- **Presentation layer:** references ASP.NET Core packages and the Application and Infrastructure projects.

---

### 4.5 Enforcement Mechanisms

**Layer boundaries:**

- Project references — compiler-level enforcement of DR-01 through DR-06.
- Architecture tests — verify no Application type references a persistence-framework namespace; no Presentation type has a persistence or DbContext parameter; no Domain type has a framework reference.
- Code review — "no business logic in controllers"; "no persistence types in Application."
- Compiler warnings as errors on Domain and Application projects.

**Module boundaries (per §3.7):**

- C# `internal` visibility — hides module-internal types.
- Architecture tests — verify the cross-module rules from §3.7.4.
- Code review — structural rules.

---

## 5. Data Access Strategy

---

### 5.1 Persistence Approach

Persistence contracts owned by Application, implemented by Infrastructure, over EF Core and SQL Server.

The persistence layer is inverted:

- Application defines the persistence contracts it needs, expressed in domain terms (load an entity graph, persist changes, execute queries that return DTOs). Application does not know about any persistence technology.
- Infrastructure provides the implementations, using EF Core and SQL Server. Application never references EF Core.

This structure makes the Application layer testable without a database and enables the persistence technology to be replaced without changing business logic. The pattern choice (repository, unit of work, query services) is documented in ADR-0003.

The specific contract identifiers, method signatures, and per-module granularities are defined in the Technical Design Document. This document specifies the boundary and its responsibilities.

---

### 5.2 Domain Entities vs Persistence Entities

Domain entities are the persistence targets — mapped via entity configurations in Infrastructure. No persistence attributes on domain classes. The domain classes remain persistence-ignorant.

---

### 5.3 The Persistence Boundary

Application owns the persistence contracts. These contracts cover:

- **Entity persistence** — loading, adding, and removing entity graphs on the write path.
- **Query execution** — read-side projections that return DTOs.
- **Transaction scope** — establishing, committing, or rolling back a unit of work.
- **Cross-cutting persistence concerns** — file storage, current-user context, and user provisioning.

Infrastructure implements these contracts. The DbContext, entity configurations, migrations, and all concrete implementations live in Infrastructure.

**Architectural constraints on the boundary:**

- **Application is framework-free.** It does not reference EF Core, ASP.NET Core Identity, or any other persistence-framework package. Its only persistence-facing types are the contracts it defines.
- **Contracts do not leak persistence semantics.** They return domain entities or DTOs. They do not expose `IQueryable`, EF Core-specific types, or database-provider exceptions. When a persistence-specific exception must cross the boundary (e.g., a concurrency conflict), Infrastructure surfaces it as an Application-defined exception.
- **Transaction boundaries are explicit.** Application establishes transaction scope through a persistence contract; Infrastructure controls how that scope is realized.

The specific contracts (their names, signatures, and per-module granularity) are defined in the Technical Design Document.

---

### 5.4 The Persistence Implementation

Infrastructure provides all persistence implementations. This includes:

- **The DbContext** — the single persistence context through which all entity state is managed.
- **Entity configurations** — describing table structure, keys, constraints, indexes, value-object mappings, enum-to-string conversions, and row-version concurrency tokens.
- **Persistence implementations** for each Application-owned persistence contract.
- **Migrations** — the version-controlled schema evolution.
- **Identity integration** — the Identity user store and the coordination required for atomic user provisioning.
- **File storage implementation.**

**Architectural constraints on the implementation:**

- The DbContext is not exposed to Application. Its lifetime is scoped to the request; it is registered and resolved exclusively within the Infrastructure-provided composition root.
- Entity configurations follow the Data Model. Table names, columns, keys, foreign keys, constraints, indexes, value-object mappings, and concurrency tokens match the Data Model Document.
- Migrations are applied as an explicit deployment step (see §13.3), not auto-applied at application startup.
- Persistence implementations are the only place persistence-framework types appear. No Application type references them.

---

### 5.5 Query Strategy

Two patterns, both through the persistence boundary:

1. **Entity graph loading (write path)** — the entity graph is loaded when a domain method needs to be called; mutations are persisted through the unit-of-work contract.
2. **DTO projections (read path)** — read-side projections bypass entity loading, returning DTOs directly.

Application's services combine these: write operations use entity persistence contracts plus the unit of work; read operations use query contracts.

---

### 5.6 Transaction Boundaries

One transaction per Application service method that mutates state. A single save through the unit-of-work contract for single-entity changes; an explicit transaction scope through the unit-of-work contract for cross-entity operations.

**Retry safety** — when Infrastructure's persistence provider has transient-failure retry enabled, the unit-of-work contract's explicit transaction scope must be retry-safe. Infrastructure is responsible for this; Application is not.

**Cross-module transactions** — a single Application service method may read across modules via their public persistence contracts and write to its own module's entities. The transaction spans the entire method.

---

### 5.7 Concurrency Handling

Row-versioning protects individual rows from lost updates. When two users update the same row concurrently, one succeeds and one receives a concurrency conflict surfaced by Infrastructure through an Application-defined exception.

Row-versioning does **NOT** protect multi-row business invariants. Examples where a business invariant spans rows:

- "Submittal number is unique per project per spec section" — protected by a unique database index.
- "One review per revision" — protected by a unique database index.
- "Current revision always points to the highest-numbered revision" — enforced by Application service logic within a transaction. This is a documented residual risk; periodic reconciliation (out of v1 scope) or a database trigger could detect drift.

**Concurrency conflict handling** — Infrastructure surfaces persistence-provider concurrency conflicts as an Application-defined concurrency exception. Application services may retry (when the operation is safe to retry) or propagate the conflict to the user; Presentation maps the conflict to an HTTP 409 response.

---

### 5.8 Migration Strategy

Migrations live in Infrastructure alongside the DbContext and entity configurations. They are applied as an explicit deployment step (see §13.3), not auto-applied at application startup.

---

### 5.9 ASP.NET Core Identity Integration

Two models, one row each:

- **The Identity user** (in the Identity table) — authentication data only.
- **The business user** (Domain) — role, display name, status.

**Authoritative role source:** the business user's role property. Roles are not stored in Identity's role tables and are not queried from Identity. Identity is used only for authentication. Authorization reads the role from the business user entity via the current-user contract.

**User provisioning:** Application defines a user-provisioning contract. Infrastructure's implementation creates both the Identity user and the business user in one atomic operation, ensuring the two remain linked by ID. Application calls one operation and receives the created user identifier.

**Current user resolution:** Application defines a current-user contract. Infrastructure's implementation reads the authenticated principal from the HTTP context and loads the corresponding business user, exposing the current user's ID, role, and project memberships. Application services consume this contract to enforce authorization and set actor fields on entities.

No federated identity, no SSO, no external OAuth.

---

## 6. Authentication and Authorization

---

### 6.1 Authentication Mechanism

Cookie-based authentication via ASP.NET Core Identity. Server-rendered MVC, not SPA.

Configuration covers password policy, lockout, cookie security attributes, and session idle expiry, per the Requirements Document. Configuration details belong to the Technical Design Document; the architectural constraint is that authentication uses cookie-based Identity and no other mechanism in v1.

---

### 6.2 Authorization Model

Authorization is checked in three places, with distinct responsibilities:

| Layer | Responsibility |
|---|---|
| **Controller** | Declares the required policy via the authorization attribute. Ensures the request reaches Application only when the coarse-grained policy is satisfied. |
| **Custom authorization handler** | Implements resource-level rules (e.g., project membership). Receives its dependencies via constructor injection. |
| **Application service** | Performs a final defense-in-depth check before mutating state, reading the business user's role through the current-user contract. |

**Two-step authorization:**

1. **Role check** — the user's business role must match the operation.
2. **Project membership check** — the user must be a member of the project the resource belongs to (except System Administrator, per RD TR-FR-008).

---

### 6.3 Role and Project Membership Enforcement

| Operation | Role | Membership |
|---|---|---|
| Create project | Project Manager | — |
| Archive project | Project Manager | Member |
| Create submittal | Submitter | Member |
| Submit revision | Submitter | Member |
| Assign reviewer | Project Manager | Member |
| Record decision | Technical Reviewer | Member + assigned to revision |
| Acknowledge | Submitter | Member |
| Override Return-By | Project Manager | Member |
| Manage spec catalog | System Administrator | — |
| Manage users | System Administrator | — |
| Manage companies | System Administrator | — |

**System Administrator exception:** bypasses the project membership check (RD TR-FR-008).

---

### 6.4 Policies and Requirements

Named authorization policies are registered in the composition root, one per required role and one for project membership.

**Custom handler for resource-level rules:** The custom authorization handler for project membership receives its dependencies via constructor injection. It reads the current user's business record through the current-user contract. If the user's role is System Administrator, the handler succeeds immediately (per RD TR-FR-008). Otherwise, the handler queries project membership through the Projects module's public persistence contract.

The handler is a cross-cutting authorization component, not a module-internal component. It intentionally reads across the Users and Projects modules through their public contracts — an authorized exception to the DR-07 rule, enforced by an architecture test exemption.

---

### 6.5 Resource-Based Authorization

For resource-specific checks (e.g., "can this user acknowledge this submittal?"), the controller or the Application service invokes ASP.NET Core's resource-based authorization with the resource and policy. This allows fine-grained checks that depend on the specific resource instance, not just on the user's global role.

---

### 6.6 User Provisioning Flow

1. System Administrator navigates to "Users → New User."
2. Submits email, display name, role, initial password.
3. The user service invokes the user-provisioning contract, which atomically creates:
   - The Identity user (authentication data).
   - The business user entity (role, display name, status) with a matching identifier.
4. The administrator shares credentials out-of-band.
5. The user logs in and may change their password.

No self-registration (BM §7.4, §13.2 C7). No invitation email. No forced password change on first login.

---

### 6.7 Security Boundaries

| Boundary | Enforcement |
|---|---|
| Anonymous access | Only login, access-denied, and static-asset routes are public |
| Tenant boundary | Single-tenant deployment; the database is the tenant |
| Role boundary | Custom authorization policies reading the business user role |
| Project boundary | Project-membership policy + Application-level membership checks |
| Reviewer assignment | Assigned-reviewer policy + assignment check in the Application service |
| System Administrator exception | Explicit override in the custom membership handler |

---

## 7. Cross-Cutting Concerns

---

### 7.1 Logging and Observability

Structured logging through the .NET logging abstractions. Log levels: Information (business events), Warning (recoverable anomalies, concurrency conflicts, authorization failures), Error (unmapped exceptions), Debug (development only).

Structured fields include request identifier, user identifier, entity type, and entity identifier.

Sinks: console in development, file in production, optionally an external sink in deployments that require it.

Application services log business events. Domain entities do not log; they throw exceptions.

---

### 7.2 Error Handling

| Exception category | Source | HTTP | Response |
|---|---|---|---|
| Domain exception | Domain | 400 | Error page with message |
| Not-found exception | Application | 404 | 404 page |
| Authorization exception | Application | 403 | Access denied |
| Concurrency conflict exception | Application (surfaced by Infrastructure) | 409 | "Reload and retry" |
| Unmapped exception | Any | 500 | Generic error; details logged |

No stack traces shown to users in production.

---

### 7.3 Validation Strategy

- **Input format validation** — Presentation, on view models.
- **Business rule validation** — Domain, through entity methods and value object constructors.
- **Cross-entity validation** — Application services, before invoking domain methods.

Server-side only; client-side is convenience.

---

### 7.4 File Storage

**Contract** owned by Application. The contract exposes operations to save a file (returning a file reference that describes the saved file), open a file for reading, and delete a file. Method-level signatures belong to the Technical Design Document.

**Implementation** owned by Infrastructure. The default implementation stores files on the local filesystem under a configured root that is outside the web root. Alternative implementations (e.g., cloud blob storage) can be substituted at the composition root without changing Application.

**Architectural constraints:**

- Files are stored outside the web root.
- Storage paths are server-generated; the client-supplied filename is preserved as metadata only.
- Content type allowlist and size limit are enforced at upload.
- Path traversal protection is enforced on read.
- Files are not served as static content; downloads are authorized through the corresponding controller action.

**Partial-failure handling:** the Application service saves the file before persisting the associated entity. If the file save succeeds and the database commit fails, an orphan file is left on disk (not visible to users). If the file save fails, no entity is persisted. This ordering prevents dangling database references to missing files.

---

### 7.5 In-Application Reminder Surface

No background jobs. Reminders are queried at request time.

**Reminder categories:**

1. Overdue reviews.
2. Approaching reviews.
3. Submittals awaiting acknowledgement where the current user is a Submitter.
4. Submittals awaiting reviewer assignment where the current user is a Project Manager.

The dashboard service composes these from other modules' public query contracts. The queries use the indexes designed in the Data Model for these patterns.

**Deferred (out of v1):** email delivery, scheduled jobs, push notifications.

---

### 7.6 Configuration Management

Configuration is provided through environment variables, secret storage (production), and environment-specific configuration files. Configuration sections cover connection strings, file storage options, identity options, and reminder thresholds. Configuration values are validated at startup (fail-fast).

---

### 7.7 Audit and History

Three levels of history:

1. **Business audit tables** — status transitions, return-by overrides, and review reassignments — append-only. Created by Domain, persisted by Infrastructure through the unit of work. Exposed to other modules only through the Submittals module's public query contract (returning DTOs).
2. **Entity audit fields** — created-by, submitted-at, decided-at, etc. — captured by entities on state changes.
3. **Application-level logging** — structured business events.

**Ownership:** audit record creation belongs to Domain. Application services never construct audit records directly. When a Submittal's decision operation is invoked, the Submittal internally appends a status transition. The same applies to return-by override records (created by the Revision) and review reassignment records (created by the Review).

The unit of work persists the entire entity graph atomically, including the appended audit records.

Optional database permissions or triggers can provide defense-in-depth.

---

## 8. External Integrations

---

### 8.1 External System Context

No business integrations in v1. The application does not call external business systems: no email, no external APIs, no message queues, no third-party document management.

Cloud hosting services are deployment infrastructure, not business integrations. They are selected at deployment time via configuration and do not require changes to the application's business logic.

---

### 8.2 Excluded Business Integrations (v1)

- External construction management platforms
- Third-party document management systems
- Email delivery services
- External notification providers
- Payment services
- External business APIs

---

### 8.3 Future Integration Points

When integrations are added, they become new contracts in Application with implementations in Infrastructure. None of these require changes to Domain or to existing Application service logic. A future integration would be a new module following the same rules.

---

### 8.4 Integration Boundaries

When integrations are added, an anti-corruption layer sits in Infrastructure. Application talks to contracts; the Domain remains unaware of external systems.

---

## 9. Presentation Layer

---

### 9.1 MVC Structure

Controllers and view-model folders are aligned with module names (one controller folder per module, one view-model folder per module). This is naming convention, not enforced structure — the Web layer's modules are less strictly bounded than those in Domain and Application, because controllers are thin and the risk of cross-module contamination is low.

---

### 9.2 Controllers and Actions

Controllers are thin. They bind the request, invoke an Application service, map the result to a view model, and return the view.

Controllers do not access persistence directly — for anything. Not even for lookups. All reads and writes go through Application services.

**Typical write action:** the controller receives a POST with a form model; on validation failure it re-renders the view; on success it invokes the corresponding feature service with the parameters for the operation and the request's cancellation token. The service returns a result containing the entity identifier, which the controller uses to redirect to the details view.

Enforce "no persistence in controllers" via code review and (optionally) an architecture test that asserts no Presentation type has a persistence or DbContext parameter.

---

### 9.3 View Models

Input view models for form validation; output view models for display shaping. Mapping between DTOs and view models happens in the controller. View models are never shared with Application.

---

### 9.4 Razor View Organization

Views are organized by controller. A shared layout provides common chrome. Anti-forgery tokens are generated by Razor form helpers and validated by the framework on state-changing requests — both are required; generation alone is insufficient.

---

### 9.5 Client-Side Assets and Styling

Bootstrap 5, jQuery (for Bootstrap plugins and validation), no SPA, no TypeScript build. Static assets in the web root with cache headers and version query strings.

---

## 10. Application Layer

---

### 10.1 Service Shape — Feature-Based

One service class per feature, containing read and write methods. Each service belongs to a module and interacts with that module's persistence contracts, plus other modules' public contracts when needed.

| Service | Module | Responsibility |
|---|---|---|
| ProjectsService | Projects | Project CRUD, archive, review period, spec section selection, membership |
| SubmittalsService | Submittals | Submittal lifecycle, document management, audit retrieval |
| UsersService | Users | User CRUD, deactivation, password reset |
| CompaniesService | Companies | Responsible company CRUD |
| SpecSectionsService | SpecSections | Spec section CRUD |
| DashboardService | Dashboard | Reminders, summary counts |

No CQRS. No MediatR. Services registered in DI and injected directly.

---

### 10.2 Method Parameters and Result Types

- Simple parameters when the list is short (identifiers, current-user context, an optional date).
- Parameter objects when the list is long.
- Return DTOs, paged results, or result objects.

---

### 10.3 Cross-Entity Rule Enforcement

Each Application service checks the cross-entity rules defined in the Domain Model before invoking domain methods. Cross-module reads go through the other module's public contracts. Role + membership enforcement is also applied via authorization.

---

### 10.4 State Transition Coordination

The Application service orchestrates each transition:

1. Load the entity graph through its persistence contract.
2. Verify transition preconditions (using its own contracts and, where required, other modules' public contracts).
3. Invoke the domain method — which creates the status transition record internally.
4. Persist the entire entity graph (including the audit record) through the unit-of-work contract.
5. Log the business event.

---

### 10.5 DTOs and Mapping

DTOs are immutable data containers with no behavior. Read DTOs are produced by query contracts via direct projection. Entity-to-DTO mapping uses static factory methods or direct construction. No AutoMapper.

DTOs are organized per module. Cross-module DTOs are part of the source module's public surface.

---

### 10.6 Persistence Contract Responsibilities (Scope)

Application owns the persistence contracts it requires, but the specific contract identifiers, method signatures, and per-module granularity are the concern of the Technical Design Document. This document specifies only the responsibility categories:

- **Entity persistence** — loading, adding, and removing entity graphs.
- **Query execution** — read-side projections returning DTOs.
- **Transaction scope** — establishing, committing, or rolling back a unit of work.
- **File storage** — saving, reading, and deleting files.
- **Current-user context** — resolving the authenticated user's business identity.
- **User provisioning** — atomic creation across Identity and business-user stores.

The specific pattern (repository, unit of work, query services) and the rationale are captured in ADR-0003.

---

### 10.7 Runtime Interaction Flows

Concrete flows for the core use cases. These describe layer-by-layer responsibility at the architectural level — sequence diagrams and method-level detail belong in the Technical Design Document.

#### Flow 1 — Create Submittal

- Controller (submittal creation action, submitter policy) → invokes the submittal service.
- Application service:
  1. Verifies cross-entity preconditions (project is Active, spec section is selected in project, company is Active) through the Projects, SpecSections, and Companies modules' public contracts.
  2. Generates the next submittal number via the Submittals module's internal numbering logic.
  3. Constructs the Submittal entity with its initial Revision in Draft state.
  4. Adds the entity graph through the Submittals persistence contract.
  5. Commits via the unit-of-work contract.
- Controller redirects to the details view.

#### Flow 2 — Submit Revision

- Controller (submit action, submitter policy) → invokes the submittal service.
- Application service:
  1. Loads the submittal entity graph through its persistence contract.
  2. Verifies project membership through the Projects module's public query contract.
  3. Invokes the Submittal's submit operation, which sets the submission timestamp, computes or applies the return-by date, appends a status transition, and transitions the status to Submitted.
  4. Commits via the unit-of-work contract.
- Controller redirects to the details view.

#### Flow 3 — Review and Decision

**Assign reviewer:**

- Controller (assign action, project-manager policy) → invokes the submittal service.
- Application service: verifies reviewer validity (Technical Reviewer role + project membership) through the Users and Projects contracts; invokes the Submittal's assign-reviewer operation (creates a Review, appends a status transition, transitions to Under Review); commits via the unit-of-work contract.

**Record decision:**

- Controller (decision action, reviewer policy) → invokes the submittal service.
- Application service: verifies the caller is the assigned reviewer; invokes the Submittal's decision operation (sets the decision and comments, appends a status transition, transitions the status); commits via the unit-of-work contract.

#### Flow 4 — Approve-with-Notes and Acknowledgement

- Reviewer records Approved-as-Noted — through the decision flow above; the domain transitions the status to Awaiting Acknowledgement.
- Submitter acknowledges — the controller invokes the submittal service; the service loads the submittal, invokes the Submittal's acknowledge operation (creates the acknowledgement, appends a status transition, transitions the status to Closed), and commits via the unit-of-work contract.

#### Flow 5 — Revise and Resubmit

- Reviewer records Revise-and-Resubmit — through the decision flow; the domain transitions the status to Revision Required.
- Submitter resubmits — the controller invokes the submittal service; the service loads the submittal, verifies the current revision has a Revise-and-Resubmit decision, invokes the Submittal's submit operation (creates the next revision, appends a status transition, transitions to Submitted), and commits via the unit-of-work contract.

Full sequence diagrams belong in the Technical Design Document.

---

## 11. Domain Layer

---

### 11.1 Domain Class Organization

Organized by module and, within each module, by concept:

- **Submittals module** — Submittal, Revision, SubmittalDocument, Review, ReviewReassignment, Acknowledgement, ReturnByOverride, StatusTransition, and the Submittals value objects and enumerations. Audit entities are internal to the module.
- **Projects module** — Project, ProjectSpecSection, ProjectMembership, ProjectStatus.
- **SpecSections module** — SpecSection, SpecSectionCode, EntityLifecycleStatus.
- **Companies module** — ResponsibleCompany, CompanyType.
- **Users module** — User, UserRole, UserStatus.
- **Common** — domain exception base and shared abstractions.

---

### 11.2 Framework Independence

Domain has no `Microsoft.*` or third-party packages. Testable in isolation.

---

### 11.3 Domain Exception Model

A base domain exception with specific subtypes for invariant violations, invalid state transitions, precondition failures, and value-object validation failures. No deeper hierarchy. Domain exceptions are never caught inside Domain.

---

### 11.4 Value Object Implementation

Value objects are immutable, validate in constructor, and define value equality. Design details per Domain Model §5.

---

### 11.5 Invariant Enforcement Location

**Entity invariants** — enforced inside entity methods.

**Cross-entity rules** — enforced in the Application layer.

**Audit record ownership:** Audit records are created inside the parent entity's operations:

- When a Submittal's submit, assign-reviewer, decide, acknowledge, withdraw, or abandon operation is invoked, the Submittal appends a status transition internally.
- When a Revision's override-return-by-date operation is invoked, the Revision creates a return-by override record.
- When a Review's reassign operation is invoked, the Review creates a review-reassignment record.

The Application layer never constructs these audit records directly. The unit of work persists the entity graph and its appended records atomically.

---

### 11.6 Cross-Module Domain Reference Rules

- A Domain entity may hold an identifier reference to another module's entity (e.g., `Submittal.ProjectId`), but must not hold an object reference to another module's entity.
- Value objects may cross module boundaries when they represent a shared concept.
- Domain exceptions are shared across modules via the Common module.

Enforcement is via architecture tests.

---

## 12. Infrastructure Layer

---

### 12.1 Infrastructure Components

Infrastructure provides:

- **Persistence infrastructure** — DbContext, entity configurations, migrations.
- **Persistence implementations** — implementations of the Application's persistence contracts, grouped by module.
- **Identity integration** — Identity user store configuration, user-provisioning implementation, current-user implementation.
- **File storage implementation** — local filesystem in v1; optional alternative implementations.
- **Composition root** — a DI extension method that wires all implementations into the container, called only from the Presentation's composition root.

---

### 12.2 DbContext and Entity Configuration

The DbContext owns all entity sets and applies all entity configurations. Entity configurations describe table names, columns, keys, foreign keys, constraints, indexes, value-object mappings, enum-to-string conversions, and row-version concurrency tokens, per the Data Model.

The DbContext is registered with scoped lifetime, matching the request scope.

---

### 12.3 Persistence Implementations

Each persistence implementation wraps the DbContext and provides the operations defined by its Application-owned contract. Persistence implementations do not expose `IQueryable` to Application. They do not own transaction boundaries — persistence is committed through the unit-of-work contract.

---

### 12.4 Unit of Work Implementation

The unit-of-work implementation wraps the DbContext and provides transaction scope and change persistence. It exposes an execution-strategy-aware mechanism for explicit transactions so that transient-failure retry is safe.

---

### 12.5 File Storage Implementation

The file-storage implementation writes to a configured root outside the web root. Reads verify the resolved path stays within the root. Storage names are server-generated. Deletion removes the file. The implementation can be swapped for an alternative (e.g., cloud storage) at the composition root without changing Application.

---

### 12.6 Identity Implementation

The Identity user type extends the framework's user base with a Guid key. The Identity user store uses EF Core. The user-provisioning implementation coordinates Identity user creation with business-user creation atomically. The current-user implementation reads the authenticated principal from the HTTP context and loads the business user.

Identity roles are not used; the business user's role is authoritative.

---

### 12.7 Composition Root

The composition root is a DI extension method provided by Infrastructure. It registers the DbContext, entity configurations, persistence implementations, unit of work, Identity stores, file storage, current-user service, and user-provisioning service. It is called only from the Presentation's composition root. Application and Domain have no knowledge of the composition root.

---

## 13. Deployment Architecture

---

### 13.1 Deployment Topology

Single application instance. SQL Server. File storage (local disk or cloud blob storage, depending on host).

---

### 13.2 Environment Configuration

- **Development** — local database, user secrets, local file storage.
- **Staging** — production-like configuration, secret storage, real database.
- **Production** — production database, secret storage, production file storage.

---

### 13.3 Database Connectivity

SQL Server 2019+. Retry on transient failures enabled at the persistence layer. Migrations applied as an explicit deployment step.

---

### 13.4 Application Hosting

**Option A — IIS:** persistent local disk is available; suitable for on-premise deployment.

**Option B — Azure App Service:** local disk is ephemeral; the deployment must use either a persistent per-instance directory or cloud blob storage through the file-storage implementation.

**Secrets:** connection strings and storage credentials in secret storage (Key Vault or environment variables). Never in source-controlled configuration files.

**Backups and recovery:** scheduled database backups. File storage backups (blob storage has built-in redundancy; local disk requires scheduled backup). Recovery procedure documented in the Deployment & Operations Document.

**Health checks:** a health endpoint reports database connectivity and file storage availability, consumed by the load balancer.

No containerization in v1.

---

### 13.5 Single-Tenant Deployment Model

One deployment = one tenant. One database, one file storage root. No tenant identification, no tenant routing.

---

## 14. Quality Attributes

---

### 14.1 Performance

- Server-side pagination for all list views.
- Indexes per Data Model §6.
- Read projections for read paths; no entity loading for reads.
- Asynchronous I/O throughout.
- No caching layer in v1.

**Target:** P95 page render < 1.5 s at 10,000 submittals, 50 concurrent users.

---

### 14.2 Reliability and Recoverability

- Row-versioning for per-row optimistic concurrency.
- Transactions per Application service method.
- Retry on transient persistence failures at the persistence layer.
- Recoverability: scheduled database backups. File storage backup per hosting choice. Recovery targets documented in Deployment & Operations.
- Residual risk: multi-row business invariants (e.g., the current revision reference) are not enforced by row-versioning; they are enforced by Application service logic. Periodic reconciliation (out of v1 scope) can detect drift.

---

### 14.3 Scalability

Single instance in v1. Scaling to multiple instances would require shared session state (already stateless), shared file storage (blob rather than local disk), and connection pooling (already in place). None are designed in v1, but the file-storage contract anticipates the migration.

---

### 14.4 Observability

Structured logging with request correlation, business event logging, and a health endpoint. No external observability sink in v1.

---

### 14.5 Security

Authentication via cookie-based Identity. Authorization via policies and custom handlers reading the business user role. CSRF protection via token generation and validation. SQL injection prevented by parameterized queries at the persistence layer. XSS prevented by output encoding. File uploads protected by content-type allowlist, signature check, size limit, path traversal prevention, and authorization on download. Secrets in secret storage. HTTPS enforced in production.

---

### 14.6 Maintainability

- Layered architecture with clear layer responsibilities.
- Dependency inversion for persistence — Application defines the contracts; Infrastructure implements them. Business logic is insulated from persistence technology.
- Domain isolation.
- Module decomposition — capability-aligned namespaces with public/internal boundaries.
- Feature-based organization.
- No magic — no MediatR, no AutoMapper, no DDD aggregates, no domain events.

---

### 14.7 Testability

- **Domain unit tests** — pure, fast, no infrastructure.
- **Application unit tests** — services tested against test doubles of the persistence contracts. No database required.
- **Infrastructure integration tests** — persistence implementations tested against a real SQL Server (LocalDB or containerized). Verify persistence behavior and mapping correctness.
- **End-to-end tests** — full request flow tested against a test database.
- **Architecture tests** — verify layer rules and module boundary rules. Run as part of the standard test suite.

---

### 14.8 Data Integrity

- Referential integrity via foreign keys (Data Model §4).
- Unique constraints (Data Model §5.1).
- Check constraints (Data Model §5.2).
- Row-versioning for optimistic concurrency.
- Append-only audit tables enforced by convention, internal visibility, and optional database permissions.
- Application-layer cross-entity rule enforcement.

---

## 15. Conclusion

---

This document defines the architectural design of the Construction Submittal Tracker.

- **Architectural style:** Layered with domain-centric dependency flow and dependency inversion for persistence, organized as a modular monolith.
- **Layers:** Presentation, Application, Domain, Infrastructure. Application owns all persistence contracts; Infrastructure implements them. The DbContext lives in Infrastructure.
- **Modules:** Submittals, Projects, Users, SpecSections, Companies, Dashboard, Common — logical units within each layer, enforced by internal visibility and architecture tests.
- **Dependency direction:** Domain → nothing; Application → Domain (and only its own contracts); Infrastructure → Application + Domain (implements Application's contracts); Presentation → Application + Infrastructure (composition root). No circular dependencies. No Application → Infrastructure dependency.
- **Persistence:** Contracts owned by Application; implementations in Infrastructure over EF Core. Specific contract identifiers, method signatures, and per-module granularity are defined in the Technical Design Document. The pattern and rationale are captured in ADR-0003.
- **Authorization:** Business user role is authoritative; Identity used for authentication only; System Administrator bypasses project membership checks.
- **Cross-cutting concerns:** Structured logging, error handling, validation, file storage with partial-failure handling, in-app reminders as a query.
- **External integrations:** None in v1. Cloud hosting infrastructure is distinct from business integrations.
- **Deployment:** Single-tenant, single-instance. IIS or Azure App Service. File storage choice driven by hosting.
- **Quality attributes:** Performance, reliability, recoverability, scalability, observability, security, maintainability, testability, data integrity — each with a defined strategy.

The next steps are the Technical Design Document for concrete interface and class designs, method signatures, and framework configuration; the Architecture Decision Records capturing the rationale for each structural choice; and the Project Initialization phase for materializing this structure in a solution with four projects and six modules.

---

*End of document.*
