# Module Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Module Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.2 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.1, Data Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 2 of 8 |

---

## 1. What Is Module Design?

A module is a business-concept-aligned unit of code that owns a specific set of business concepts and the behaviors that operate on them. It spans all four layers (Domain, Application, Infrastructure, Presentation) as a namespace-based slice within a single deployable application. It exposes a controlled public surface to other modules and keeps everything else internal, so modules collaborate only through declared contracts.

Module design answers two questions:

- **What belongs to which module** — the ownership rule that assigns each business concept and behavior to exactly one module.
- **How modules interact** — the rules that allow modules to collaborate without losing their independence.

Module design is what makes the rest of the technical design work. Without it, the layered architecture would produce well-structured tiers containing an undifferentiated mass of code, and the capability documents (Security, File Storage) would have no stable surface on which to build.

### 1.1 Relationship to Other Design Documents

- **Layer documents** (Domain Design, Application Design, Infrastructure Design, Presentation Design) describe how code is written inside each tier.
- **Capability documents** (Security Design, File Storage Design) describe how a cross-cutting concern is implemented end-to-end.
- **Module Design** (this document) describes how the codebase is horizontally decomposed and how the pieces talk to each other.

### 1.2 Scope

**In scope:**

- Module inventory and ownership.
- Module public surfaces.
- Module encapsulation rules.
- Cross-module dependency and communication rules.
- Type visibility conventions.
- Module dependency matrix.
- Enforcement mechanisms.
- A worked example.

**Out of scope:**

- The internal design of any module — Domain Design, Application Design.
- The implementation of any specific capability — Security Design, File Storage Design.
- Solution structure and build configuration — Infrastructure Design.
- Testing strategy — Test Strategy Document.

### 1.3 Traceability

| Section | Derived from |
|---|---|
| §2.1 Module Inventory and Ownership | Architecture Design §2.1 (four-layer style), §3.7.1 (module organization) |
| §2.2 Module Public Surface | Architecture Design §3.7.2, §3.7.3 |
| §2.3 Module Encapsulation Rules | Architecture Design §3.7.4, §3.7.5 |
| §2.4 Cross-Module Dependency Rules | Architecture Design §3.7.4, §4.1 (DR-07) |
| §2.5–§2.6 Cross-Module Communication | Architecture Design §3.7.4 |
| §2.7 Type Visibility | Architecture Design §3.7.3 |
| §2.8 Module Dependency Matrix | Derived from the inventory and communication patterns |
| §2.9 Enforcement Mechanisms | Architecture Design §3.7.5, §4.5 |
| §2.10 Worked Example | Illustrative, consistent with §2.5–§2.6 |

### 1.4 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | Modular monolith — namespace-based modules, no project-per-module. | Architecture Design §3.7 |
| C-02 | Six business modules plus Common — seven modules total. | Architecture Design §2.1 |
| C-03 | No DDD aggregates, bounded contexts, or domain events. Modules are a code-organization pattern only. | Architecture Design §2.3 |
| C-04 | Cross-module references by ID only — no object navigation between modules. | Domain Design §4.11 (XMR-02) |
| C-05 | Framework-free Domain and Application — no persistence-framework types in either layer. | Architecture Design §4.4 |
| C-06 | No circular dependencies at the module level. | Architecture Design §4.1 (DR-05) |

---

## 2. Module Design and Boundaries

### 2.1 Module Inventory and Ownership

| Module | Owns these concepts | Owns these behaviors |
|---|---|---|
| **Submittals** | Submittal, Revision, SubmittalDocument, Review, ReviewReassignment, Acknowledgement, ReturnByOverride, StatusTransition, SubmittalNumber, SubmittalType, SubmittalStatus, ReviewDecision | Submittal lifecycle, revision creation, reviewer assignment, decision recording, acknowledgement, withdraw, abandon, Return-By override, submittal number generation, audit record creation |
| **Projects** | Project, ProjectSpecSection, ProjectMembership, ProjectStatus | Project lifecycle, spec-section selection, membership management, review period management |
| **Users** | User, UserRole, UserStatus | User lifecycle, current-user resolution, user provisioning coordination |
| **SpecSections** | SpecSection, SpecSectionCode, EntityLifecycleStatus | Spec section catalog, archival/restoration, code validation |
| **Companies** | ResponsibleCompany, CompanyType | Responsible company lifecycle, archival/restoration |
| **Dashboard** | *(no own domain concepts — see §2.1.1)* | Cross-module reminder queries, summary counts |
| **Common** | DomainException hierarchy, NotFoundException, ConcurrencyConflictException, AuthorizationException, ConflictException, FileReference, PagedResult<T>, IUnitOfWork, IFileStorageService | Shared cross-cutting contracts |

> **Ownership rule:** a concept is owned by exactly one module. No concept is duplicated across modules.

### 2.1.1 Dashboard — Read-Only Composition Module

The Dashboard module is a deliberate exception to the ownership model: it owns no business concepts and no business behaviors, and it does not appear in the Domain layer. It exists solely to compose reads from other modules' query contracts and present them as aggregated views.

**The Dashboard module does not:**

- Persist any state.
- Own any entities.
- Depend on any module's write service or repository.
- Invoke any module's mutation operations.

**The Dashboard module does:**

- Depend on `ISubmittalQueryService` and `IProjectQueryService` (and `ICurrentUserService`) to compose its views.
- Expose a single `IDashboardQueryService` contract that composes those reads.

This exception is recorded in §2.8's dependency matrix and does not violate CD-01 or CD-02.

### 2.1.2 Common — Shared Contracts Module

Common is the only module that no business module may be duplicated from, and it is the one module every other module is permitted to depend on. It owns:

- The domain exception hierarchy (`DomainException` and its subclasses).
- Application exceptions (`NotFoundException`, `ConcurrencyConflictException`, `AuthorizationException`, `ConflictException`).
- The `FileReference` value object (returned by `IFileStorageService.SaveAsync`).
- `PagedResult<T>` (returned by all paged query contracts).
- `IUnitOfWork` (used by every Application service).
- `IFileStorageService` (used by Application services that handle file uploads).

Common depends on no business module. It contains only types that are genuinely cross-cutting. Placing `FileReference` in Common (rather than Submittals) prevents Common from depending on Submittals, which would have created the only cycle in the system.

### 2.2 Module Public Surface

Each module exposes a public surface — the only types visible to other modules.

| Layer | Public surface |
|---|---|
| **Domain** | Public entities and value objects that other modules reference. In practice: value objects that are genuinely shared (e.g., `SpecSectionCode`); entities are typed for use in DTOs and contracts but instances are never held across module boundaries (per XMR-02). |
| **Application** | The module's feature service interface(s), the module's repository and query contracts, the DTOs the module returns to other modules |
| **Infrastructure** | Nothing — Infrastructure is consumed only by the composition root |
| **Web** | Nothing cross-module — controllers are invoked via HTTP, not by other modules |

Types not on the public surface are internal to the module.

### 2.3 Module Encapsulation Rules

| # | Rule |
|:---:|---|
| ME-01 | Every module has an explicit public surface, enumerated in the module's root namespace. |
| ME-02 | Types not on the public surface must not be referenced from outside the module. Enforced by namespace convention (internal types live under `.Internal`), architecture tests, and code review. `internal` visibility prevents cross-assembly access but does not by itself enforce module boundaries within the same assembly — see §2.9 for the actual enforcement mechanisms. |
| ME-03 | A module's DbSet access is limited to its own module's entities. Cross-module data needs go through the other module's read contract. |
| ME-04 | A module's write operations are invoked only through its public service. Other modules do not mutate a module's entities directly. |
| ME-05 | A module's audit records (e.g., the Submittals module's `StatusTransition`) are internal to the module. They are exposed to other modules only as DTOs through the module's read contract. |
| ME-06 | A module's internal helper services are not visible outside the module. |

### 2.4 Cross-Module Dependency Rules

| # | Rule |
|:---:|---|
| CD-01 | A module may depend on another module's public contracts only — public domain types, public service interfaces, public DTOs. |
| CD-02 | A module may not depend on another module's internal types, DbSets, or implementations. |
| CD-03 | Domain entities reference other modules' concepts by identifier only — e.g., `Submittal.ProjectId : Guid`, never a `Project` navigation property. |
| CD-04 | Value objects may cross module boundaries when they represent a shared concept (e.g., `SpecSectionCode`, `FileReference`). Their design is agreed between the modules that share them and owned by one. |
| CD-05 | Domain exceptions cross module boundaries via the Common module's exception hierarchy. |
| CD-06 | Circular cross-module dependencies are prohibited, with one exception: Common may be depended upon by every other module. Common itself must depend on no business module. |

### 2.5 Cross-Module Read Communication

Cross-module reads follow this pattern:

- Caller (Application service of module A) invokes a read contract belonging to module B — e.g., a query service that returns DTOs from module B.
- Module B's read contract is the only way module A sees data owned by module B.
- Module A does not query module B's DbSets or entities directly.

**Contract shapes** (defined in Application Design — Query Contract Design):

- Return DTOs, not entities.
- Return paged results for lists.
- Expose a specific set of query methods — no `IQueryable` leakage.
- May include small projection types that combine fields from the owning module's entities into a useful shape for the caller.

### 2.6 Cross-Module Write Communication

Cross-module writes follow this pattern:

- Caller (Application service of module A) invokes a public service belonging to module B — e.g., a project-manager operation that adds a member to a project.
- Module B's service loads its own entity graph, enforces its own invariants, and persists within the caller's transaction scope.
- The calling service does not construct or mutate module B's entities directly.

**Write coordination:**

- Cross-module writes participate in the caller's transaction via the shared unit-of-work contract.
- Failure in module B's operation rolls back the entire caller operation.
- Read operations performed by module B during the write follow module B's read contract.

> **Terminology note:** "public service" (not "write contract") is the term used throughout this document. There is no separate "write contract" abstraction — cross-module writes go through the target module's public service interface.

### 2.7 Module-Internal vs. Public Type Conventions

| Type | Visibility | Cross-assembly access |
|---|---|---|
| Feature service interface | Public | Consumed by Presentation (cross-assembly) — every feature service must be public |
| Repository contract | Public | Implemented by Infrastructure (cross-assembly) |
| Query contract | Public | Implemented by Infrastructure (cross-assembly), consumed by other modules |
| Entity (on public surface) | Public | Referenced in cross-module DTOs and contracts |
| Entity (module-internal) | Internal + `[InternalsVisibleTo("SubmittalTracker.Infrastructure")]` | Materialized by Infrastructure |
| Audit entity | Internal + `[InternalsVisibleTo("SubmittalTracker.Infrastructure")]` | Materialized by Infrastructure |
| DTO (cross-module) | Public | Returned by contracts |
| DTO (module-internal) | Internal | Not exposed across assemblies |
| Helper service | Internal | Not exposed across assemblies |
| Domain exception (module-specific) | Internal | Cross-module only via the Common hierarchy |
| Value object (shared) | Public | Shared across modules |

> **Convention:** the module's root namespace contains only types that are part of the public surface. Internal types live under the module's `.Internal` sub-namespace. This makes the boundary visible in the namespace tree.

### 2.8 Module Dependency Matrix

The matrix shows which modules depend on which. Rows are the caller module; columns are the target module.

| From ↓ / To → | Submittals | Projects | Users | SpecSections | Companies | Dashboard | Common |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| **Submittals** | — | Q | Q + U | Q + VO | Q | — | Common |
| **Projects** | — | — | Q + U | Q | — | — | Common |
| **Users** | — | — | — | — | — | — | Common |
| **SpecSections** | — | — | U | — | — | — | Common |
| **Companies** | — | — | U | — | — | — | Common |
| **Dashboard** | Q | Q | U | — | — | — | Common |

**Legend:**

- **Q** — depends on the target module's query contract(s).
- **U** — depends on the target module's current-user contract (`ICurrentUserService`).
- **VO** — depends on the target module's value object(s) (e.g., `SpecSectionCode`).
- **Common** — depends on Common's shared contracts (unit of work, exceptions, `FileReference`, `PagedResult<T>`).
- **—** — no dependency.

**Observations from the matrix:**

- **Users** is depended on by every other module. This is expected: the current-user contract and user lookup are universally needed. Users itself depends on nothing except Common.
- **Common** is depended on by every module. Expected — it holds the shared contracts.
- **Submittals** is the heaviest dependency. It reads from Projects, Users, SpecSections, and Companies. This is consistent with its role as the central lifecycle module.
- **Dashboard** only reads. It depends on Submittals' and Projects' query contracts and Users' current-user contract — no writes.
- **No cycles exist.** Common depends on no business module; Users depends on no other business module.

### 2.9 Enforcement Mechanisms

| Mechanism | What it enforces |
|---|---|
| **Namespace conventions** | Modules map to top-level namespaces under each layer. Internal types live under `.Internal`. The convention is verifiable by inspection. |
| **`internal` visibility** | Prevents access from other assemblies. Does not enforce module boundaries within the same assembly (e.g., code in the Submittals module can reference internal types from the Projects module because both are in the same assembly). |
| **`[InternalsVisibleTo]`** | Allows cross-assembly access to internal types when required (e.g., Infrastructure materializing internal Domain entities). Applied at the assembly level, not the module level. |
| **Architecture tests** (NetArchTest / ArchUnitNET) | The primary enforcement for module boundaries. Verify that: (a) no type in `Application.<ModuleX>` references another module's internal types; (b) no Domain entity in module X has an object-typed property pointing to a Domain entity from module Y; (c) no Application service references an Infrastructure type; (d) no type in Application references EF Core or Identity. |
| **Code review** | Enforces structural rules that cannot be automated: minimal public surface, no audit-record leakage through module APIs, no `IQueryable` leakage from query contracts. |

**Architecture test naming convention:** tests are named to identify the rule they enforce, e.g., `ME_02_InternalTypesNotReferencedCrossModule`, `CD_03_EntitiesReferenceByIdOnly`, `CD_06_NoCircularModuleDependencies`. This makes a failing test trivially traceable back to this document.

> **Cross-assembly access to internal types:** internal Domain entities (e.g., `StatusTransition`) must be accessible to Infrastructure for EF Core materialization. This is achieved by `[InternalsVisibleTo("SubmittalTracker.Infrastructure")]` on the Domain assembly. This is the only `InternalsVisibleTo` allowance in the system. If additional cross-assembly needs arise, they are added here explicitly.

### 2.10 Worked Example — Project Creation That Adds a Member

This example illustrates §2.5 and §2.6 with a concrete flow.

**Scenario:** A Project Manager creates a new project and adds a Submitter to it as part of the same operation.

**Flow:**

1. Controller (`ProjectsController.Create`) in Presentation receives the form. Authorization policy `ProjectManagerOnly` is satisfied.
2. Controller invokes `ProjectsService.CreateProjectAsync(request)` — a public service of the Projects module (Application layer).
3. `ProjectsService` (Projects module):
   - Reads the current user via `ICurrentUserService` (Users module's public contract — Q + U dependency in the matrix).
   - Validates that the user to add exists via `IUserQueryService` (Users module's public contract — Q + U).
   - Validates that the selected spec section exists via `ISpecSectionQueryService` (SpecSections module's public contract — Q).
   - Creates the `Project` entity in the Projects domain (no cross-module construction — `Project` only holds `CreatedByUserId : Guid`).
   - Adds a `ProjectMembership` for the new user (`ProjectMembership` holds `UserId : Guid`).
   - Persists both entities via `IUnitOfWork.SaveChangesAsync` (Common's public contract).
4. Return a `CreateProjectResult` DTO to the controller, which redirects to the project's details view.

**What this example demonstrates:**

- Cross-module reads go through query contracts (Users, SpecSections) — not direct DbSet access.
- Cross-module data is referenced by ID only — `Project.CreatedByUserId` and `ProjectMembership.UserId` are `Guid`s.
- The write happens within the Project module's service — Users is read, not written.
- Transaction scope spans the whole operation — a failure in any step rolls back the entire creation.

---

*End of Module Design.*
