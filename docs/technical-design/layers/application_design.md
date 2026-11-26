# Application Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Application Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.2 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.1, Data Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 3 of 8 |

---

## 1. What Is Application Design?

The Application layer coordinates use cases. It sits between Presentation (which invokes use cases) and Domain (which enforces business rules). Its job is to:

- Load entity graphs through persistence contracts.
- Verify cross-entity rules before invoking domain methods.
- Invoke domain methods that perform the actual business operations.
- Persist the resulting entity graph through the unit of work.
- Return DTOs to Presentation.

The Application layer owns the persistence contracts. Repository interfaces, query interfaces, unit of work, file storage, current user, and user provisioning are all defined in Application and implemented in Infrastructure. Application never references EF Core, Identity, or any persistence framework. See Module Design for the module boundaries that govern this layer.

This document specifies the contracts, feature-service patterns, cross-cutting application designs, and reminder query design that define how Application code is written.

> **Scope note:** Persistence implementation patterns — how query projections, tracking, entity loading, pagination, and indexes are actually implemented — belong to Infrastructure Design, not this document.

---

## 2. Persistence Contracts

### 2.1 Contract Design Conventions

| # | Convention |
|:---:|---|
| PC-01 | Contracts are interfaces, defined in the Application layer, and named `I<Concept><Role>` (e.g., `ISubmittalRepository`, `ISubmittalQueryService`, `IUnitOfWork`). |
| PC-02 | Contracts are module-scoped — each module owns its repository and query contracts. Contracts that cross module boundaries (feature service interfaces, query contracts) are declared `public` and consumed cross-assembly by Presentation and Infrastructure. |
| PC-03 | Contracts use async signatures throughout — `Task<T>` or `ValueTask<T>` returning methods, with `CancellationToken` as the last parameter where cancellation is meaningful. |
| PC-04 | Contracts do not expose `IQueryable<T>`. They expose named operations that hide the query implementation. |
| PC-05 | Contracts do not reference EF Core types, Identity types, or any persistence-framework types. |
| PC-06 | Contracts return domain entities (for write paths) or DTOs (for read paths). Never a mix within the same contract. |
| PC-07 | Contracts throw application exceptions (`NotFoundException`, `ConcurrencyConflictException`, `AuthorizationException`, `ConflictException`) defined in the Common module. They never throw persistence-provider exceptions. |
| PC-08 | Contracts are implemented in the Infrastructure layer, one implementation per contract. |

### 2.2 Repository Contract Design (per module)

Repository contracts handle write-path operations — loading entity graphs for mutation, adding new entities, and removing entities.

| Module | Repository contract | Operations |
|---|---|---|
| Submittals | `ISubmittalRepository` | `GetByIdAsync(Guid submittalId, CancellationToken)`, `Add(Submittal submittal)`, `Remove(Submittal submittal)` |
| Projects | `IProjectRepository` | `GetByIdAsync(Guid projectId, CancellationToken)`, `Add(Project project)`, `Remove(Project project)` |
| Users | `IUserRepository` | `GetByIdAsync(Guid userId, CancellationToken)`, `GetByEmailAsync(string email, CancellationToken)`, `Add(User user)` |
| SpecSections | `ISpecSectionRepository` | `GetByIdAsync(Guid specSectionId, CancellationToken)`, `Add(SpecSection specSection)` |
| Companies | `ICompanyRepository` | `GetByIdAsync(Guid companyId, CancellationToken)`, `Add(ResponsibleCompany company)` |

**Conventions:**

| # | Convention |
|:---:|---|
| RC-01 | `GetByIdAsync` returns the full entity graph needed for the module's write operations, including owned children (revisions, reviews, audit records). Returns `null` if not found. |
| RC-02 | `Add` is a synchronous method that stages the entity for insertion. The actual write happens when the unit of work commits (§2.4). |
| RC-03 | `Remove` stages the entity for deletion. Rarely used — most "deletion" is via terminal status. |
| RC-04 | Repository contracts do not expose query methods. Reads go through the query contract (§2.3). |
| RC-05 | Repository contracts do not expose collections or enumerations. All operations are by identity. |

### 2.3 Query Contract Design (per module)

Query contracts handle read-path operations — projections that return DTOs.

| Module | Query contract | Purpose |
|---|---|---|
| Submittals | `ISubmittalQueryService` | Submittal list, submittal details for display, submittal audit history, reviewer-assigned submittals |
| Projects | `IProjectQueryService` | Project list, project summary, project members, reviewer candidates |
| Users | `IUserQueryService` | User list, user lookup by email |
| SpecSections | `ISpecSectionQueryService` | Spec section catalog, spec sections for project selection |
| Companies | `ICompanyQueryService` | Company list, active companies |
| Dashboard | `IDashboardQueryService` | Composite reminder and summary queries |

**Common signature patterns:**

- `Task<PagedResult<TDto>> ListAsync(<filter>, int page, int pageSize, CancellationToken)` — for paged lists.
- `Task<TDto?> GetByIdAsync(Guid id, CancellationToken)` — for detail views (returns `null` if not found).
- `Task<IReadOnlyList<TDto>> ListAllAsync(<filter>, CancellationToken)` — for dropdowns and reference data.
- `Task<int> CountAsync(<filter>, CancellationToken)` — for count-only queries where pagination is not relevant.

**Conventions:**

| # | Convention |
|:---:|---|
| QC-01 | Query contracts return DTOs only. Never entities, never `IQueryable`. |
| QC-02 | Query contracts are always public — they are the module's read surface for other modules. |
| QC-03 | Filters are passed as parameter objects (`SubmittalListFilter`, `UserListFilter`) with all-optional properties, allowing the caller to specify only what they care about. |
| QC-04 | Pagination uses the shared `PagedResult<T>` type (see §2.8). |
| QC-05 | Query contracts may compose data from multiple entities within the owning module. They do not join to other modules' entities. |
| QC-06 | Query contracts do not throw on empty results — they return empty collections or `null`. |

### 2.4 Unit-of-Work Contract Design

Contract: `IUnitOfWork` in Common module.

```csharp
Task<int> SaveChangesAsync(CancellationToken ct = default);
Task<T> ExecuteInTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    CancellationToken ct = default);
```

**Semantics:**

| # | Convention |
|:---:|---|
| UW-01 | `SaveChangesAsync` commits all pending changes staged in the current request scope. Returns the number of state entries written. |
| UW-02 | `ExecuteInTransactionAsync` runs the supplied operation within an explicit transaction. On success, commits. On exception, rolls back and rethrows. |
| UW-03 | All transactions in the system are scoped to the current request. There are no long-running transactions or cross-request transactions. |
| UW-04 | The unit of work is scoped per HTTP request and manages a single `DbContext`. |
| UW-05 | Explicit transaction execution is retry-safe when the persistence provider's retry mechanism is enabled. The implementation handles retry coordination internally. |
| UW-06 | Application services may compose multiple operations within a single `ExecuteInTransactionAsync` block when atomicity across operations is required. |

### 2.5 File-Storage Contract Design

Contract: `IFileStorageService` in Common module.

```csharp
Task<FileReference> SaveAsync(
    Stream content,
    string fileName,
    string contentType,
    CancellationToken ct = default);

Task<Stream> OpenReadAsync(
    string storagePath,
    CancellationToken ct = default);

Task DeleteAsync(
    string storagePath,
    CancellationToken ct = default);
```

`FileReference` is a value object owned by the Common module — it is returned by the file-storage contract and consumed by any module that handles file uploads (currently Submittals). It contains `FileName`, `ContentType`, `SizeBytes`, `StoragePath`, and `Description`.

**Semantics:**

| # | Convention |
|:---:|---|
| FS-01 | `SaveAsync` writes the stream to storage and returns a `FileReference` describing the stored file (filename, content type, size, storage path). |
| FS-02 | `SaveAsync` does not enforce content-type allowlists or size limits — those are enforced by the Application layer (see File Storage Design §4). The contract assumes the caller has already validated. |
| FS-03 | `OpenReadAsync` returns a readable `Stream`. The caller is responsible for disposing it. Throws `FileNotFoundException` if the storage path does not exist. |
| FS-04 | `OpenReadAsync` validates that the storage path resolves within the configured root. Throws `SecurityException` (or a domain-wrapped equivalent) if the path escapes the root. |
| FS-05 | `DeleteAsync` removes the file. Idempotent — deleting a non-existent file succeeds silently. |
| FS-06 | Storage paths are opaque strings to callers. Callers receive them from `SaveAsync` (via `FileReference`) and pass them back to `OpenReadAsync` / `DeleteAsync`. |
| FS-07 | The implementation determines the physical storage mechanism (local filesystem, blob storage, etc.). Application never assumes a specific storage backend. |

### 2.6 Current-User Contract Design

Contract: `ICurrentUserService` in Users module (public).

```csharp
Guid? UserId { get; }
UserRole? Role { get; }
string? Email { get; }
bool IsAuthenticated { get; }

Task<IReadOnlyList<Guid>> GetProjectMembershipsAsync(CancellationToken ct = default);
```

**Semantics:**

| # | Convention |
|:---:|---|
| CU-01 | Properties return `null` when there is no authenticated user. Methods that require authentication fail with `AuthorizationException` when invoked unauthenticated. |
| CU-02 | The contract exposes only identity information needed for authorization and audit — never password hashes, security stamps, or other authentication internals. |
| CU-03 | `GetProjectMembershipsAsync` returns the identifiers of projects the user is a member of. Used by cross-cutting authorization checks. For System Administrator users, the returned collection may be empty (SysAdmin bypasses membership checks — the caller must check role first). |
| CU-04 | The contract resolves the current user from the HTTP request context. Outside of an HTTP request (rare), the contract returns unauthenticated state. |

### 2.7 User-Provisioning Contract Design

Contract: `IUserProvisioningService` in Users module (internal to Users module — not consumed by other modules).

```csharp
Task<User> CreateUserAsync(
    string email,
    string displayName,
    UserRole role,
    string initialPassword,
    CancellationToken ct = default);
```

**Semantics:**

| # | Convention |
|:---:|---|
| UP-01 | Creates an Identity user (authentication record) and a business `User` entity (domain record) atomically. |
| UP-02 | Returns the created business `User` entity for further use by the caller (e.g., to log the creation event). |
| UP-03 | If either creation fails, neither is persisted. Throws an application exception describing the failure (e.g., `ConflictException` for duplicate email). |
| UP-04 | The initial password is passed as a plaintext string. The implementation hashes it via Identity's mechanisms before persisting. |
| UP-05 | The contract does not expose Identity types in its signature. Callers do not know Identity exists. |
| UP-06 | This contract is the only way to create users. There is no self-registration, no direct repository-based creation that bypasses provisioning. |

### 2.8 Pagination and Filter Contract Design

**Paged result type** (in Common module):

```csharp
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
```

**Filter design conventions:**

| # | Convention |
|:---:|---|
| PF-01 | Filter objects are records with all-optional properties. Callers specify only the criteria they care about. |
| PF-02 | Filter properties use nullable types when a filter is optional (e.g., `SubmittalStatus? Status`). |
| PF-03 | Text search filters (e.g., `string? SearchTerm`) perform case-insensitive contains matching against documented fields. |
| PF-04 | Date range filters use a `DateOnly? FromDate` / `DateOnly? ToDate` pair or a dedicated `DateRange?` record. |
| PF-05 | Page is 1-based. Page size is capped at a maximum (e.g., 100) enforced by the query implementation. |
| PF-06 | Sort order is specified via a `SortBy` enumeration or string constant and a `SortDescending` boolean. Multiple sort fields are supported via an ordered list of sort criteria when needed. |

### 2.9 Concurrency Conflict Contract Design

**Exception type:** `ConcurrencyConflictException` in Common module.

- Raised by the Application layer when a persistence conflict is detected during save or transaction commit.
- Application services may retry (when the operation is safe) or propagate to Presentation.
- Presentation maps it to an HTTP 409 with a "reload and retry" message.

**Retry convention:**

| # | Convention |
|:---:|---|
| CNF-01 | Retries are only automatic for operations that are idempotent (e.g., appending an audit record). |
| CNF-02 | Retries are never automatic for operations that reflect a specific user intent (e.g., a title change, a decision recording). Those surface the conflict to the user. |
| CNF-03 | When the unit of work is invoked inside `ExecuteInTransactionAsync`, the whole operation is retried. Individual retries within an operation are not performed. |
| CNF-04 | The number of retry attempts is capped (e.g., 3) and the operation fails after exceeding it. |

---

## 3. Feature Services and Use-Case Organization

### 3.1 Use-Case Organization Principles

| # | Principle |
|:---:|---|
| UO-01 | One feature service per module, exposing all use cases for that module's concepts. |
| UO-02 | One method per use case. The method name states the operation: `CreateSubmittalAsync`, `AssignReviewerAsync`, `RecordDecisionAsync`. |
| UO-03 | Reads and writes share the service. A single service exposes both command-style methods (write) and query-style methods (read) that return DTOs. Query methods may delegate to the module's query contract. |
| UO-04 | Cross-module operations use other modules' services. If the use case requires changes in another module (e.g., adding a project member as part of creating a project), the service invokes the other module's public service method within its transaction scope. |
| UO-05 | Cross-module reads use other modules' query contracts. No cross-module `DbSet` access. |
| UO-06 | No CQRS split, no command/query objects as a framework. Command-style methods accept typed parameters directly. Parameter objects are used only when the parameter list is long. |

### 3.2 Service Design Conventions

| # | Convention |
|:---:|---|
| SD-01 | Services are `sealed` classes implementing their interface. |
| SD-02 | Services receive their dependencies via constructor injection: the module's repository and query contracts, `IUnitOfWork`, `ICurrentUserService`, `ILogger<T>`, and any other service needed (including other modules' services when cross-module writes are required). |
| SD-03 | Services are registered with scoped lifetime (matching the request scope). |
| SD-04 | Each public method corresponds to one use case. Methods that require authorization declare that requirement through policy checks (see §4.3) and via the controller's `[Authorize]` attribute. |
| SD-05 | Services do not expose internal helper methods publicly. Internal helpers live in module-internal classes. |
| SD-06 | Services do not hold state between calls. Scoped lifetime with no fields beyond injected dependencies. |
| SD-07 | Feature service interfaces are public — they are consumed cross-assembly by Presentation. Module-internal helper services are internal. |

### 3.3 Naming Conventions for Methods, Parameters, and Results

**Method naming:**

| Pattern | Example |
|---|---|
| `<Verb><Entity>Async` | `CreateSubmittalAsync`, `ArchiveProjectAsync` |
| `Get<Concept>Async` | `GetDetailsAsync`, `GetAuditHistoryAsync` |
| `List<Concept>Async` | `ListAsync`, `ListMembersAsync` |
| `Assign<Role>Async` | `AssignReviewerAsync`, `ReassignReviewerAsync` |
| `<BusinessOperation>Async` | `SubmitRevisionAsync`, `RecordDecisionAsync`, `AcknowledgeAsync` |

**Parameter naming:**

- Identifiers: `<entity>Id` (e.g., `submittalId`, `projectId`).
- User identifiers: `byUserId` or `assignedByUserId`, `reviewerUserId`, etc.
- DTOs: `<concept>` (e.g., `request`, `filter`).
- Cancellation tokens: `ct` (short) or `cancellationToken` (verbose).

**Result naming:**

- Return DTOs named `<Concept>Dto` (e.g., `SubmittalDetailsDto`, `ProjectSummaryDto`).
- Return result objects for operations named `<Operation>Result` (e.g., `CreateSubmittalResult`, `SubmitRevisionResult`).
- Return `PagedResult<TDto>` for paged lists.

### 3.4 Command/Query Method Conventions

**Command methods (writes):**

| # | Convention |
|:---:|---|
| CM-01 | Return `Task` or `Task<TResult>` where `TResult` is a result object containing at least the affected entity's identifier. |
| CM-02 | The method loads the entity graph via the module's repository contract, verifies preconditions, invokes the entity method, and persists via the unit of work. |
| CM-03 | Cross-entity rule verification is performed between loading and entity method invocation. |
| CM-04 | Domain exceptions are propagated to the caller (Presentation layer) without re-wrapping. |
| CM-05 | Application exceptions (e.g., `NotFoundException`, `AuthorizationException`) are thrown when the use case cannot proceed for reasons that are not domain violations. |
| CM-06 | The method logs the business event on success, before returning. |

**Query methods (reads):**

| # | Convention |
|:---:|---|
| QM-01 | Return `Task<TDto?>`, `Task<PagedResult<TDto>>`, or `Task<IReadOnlyList<TDto>>`. |
| QM-02 | Delegate to the module's query contract. |
| QM-03 | Do not load entities. Do not access repositories. |
| QM-04 | Do not throw `NotFoundException` for missing entities — return `null` or an empty list. Only throw for authorization failures that prevent accessing the query at all. |

### 3.5 Use-Case Internal Structure

Every command method follows the same five-phase structure:

1. **Phase 1 — Authorize.** Verify the caller has the role and (where required) project membership to invoke this use case. Authorization uses `ICurrentUserService` and, where required, the appropriate authorization check.
2. **Phase 2 — Load.** Load the entity graph via the module's repository contract. If the entity does not exist, throw `NotFoundException`.
3. **Phase 3 — Verify cross-entity rules.** Check the `CROSS-xxx` rules from the Domain Model that apply to this operation. These checks use the module's own contracts and, where required, other modules' public contracts. On failure, throw the appropriate domain or application exception.
4. **Phase 4 — Invoke domain method.** Call the entity method that performs the business operation. The method enforces invariants and creates audit records internally.
5. **Phase 5 — Persist and log.** Commit via the unit of work. Log the business event. Return a result DTO or `Task.CompletedTask` for void results.

**Conventions:**

| # | Convention |
|:---:|---|
| UCS-01 | The five phases are executed in this order. No phase is skipped. |
| UCS-02 | Transaction scope wraps phases 4 and 5 (and phase 3 if it reads data that could change between check and commit). Phase 3 checks are typically read-only. |
| UCS-03 | If phase 4 or 5 throws, the transaction rolls back. No partial state is persisted. |
| UCS-04 | The service method's structure should be obvious from a quick read — not hidden in helper methods that obscure the flow. |

### 3.6 Cross-Entity Rule Enforcement Pattern

| # | Convention |
|:---:|---|
| CR-01 | Cross-entity rules (`CROSS-xxx` from Domain Model §6.1) are enforced at the Application layer, in the service method that triggers the rule. |
| CR-02 | Rules are checked via reads from the owning module's read contracts. For example, `CROSS-001` ("Submittal's ProjectId references an Active Project") is checked by reading the project via `IProjectQueryService`. |
| CR-03 | On failure, the service throws the appropriate exception: `DomainException` if the failure is a domain-level rule, `AuthorizationException` if it is an authorization rule. |
| CR-04 | Rule enforcement is explicit — named variables and comments make clear which rule is being checked. |
| CR-05 | Rules that require reading potentially changing data are re-checked inside the transaction to prevent TOCTOU races. |

### 3.7 State Transition Orchestration Pattern

For state transitions, the service method follows:

1. Load the entity graph via the repository.
2. Verify preconditions — the service verifies any preconditions that require cross-entity data (e.g., "the reviewer must be a Technical Reviewer with project membership").
3. Invoke the entity's transition method (e.g., `submittal.RecordDecision(...)`) — the entity method performs the state transition and appends the audit record.
4. Commit via `IUnitOfWork.SaveChangesAsync` or the transaction wrapper.
5. Log the business event.

**Conventions:**

| # | Convention |
|:---:|---|
| SO-01 | The service never sets the entity's status field directly. Status transitions always go through entity methods. |
| SO-02 | The service never constructs `StatusTransition` records. The entity method creates them. |
| SO-03 | For transitions requiring multiple cross-entity checks, the checks run before the entity method. |
| SO-04 | `ClosedAt` or other terminal-state markers are set by the entity method, never by the service. |

### 3.8 Service Composition and Dependency Boundaries

| # | Convention |
|:---:|---|
| SC-01 | A service may depend on its own module's repository and query contracts, the unit of work, the current-user contract, a logger, and other modules' public services and query contracts. |
| SC-02 | A service may not depend on another module's repository or internal contracts. |
| SC-03 | A service may not depend on Infrastructure types. |
| SC-04 | Services in the Dashboard module may depend on other modules' query contracts but never their services or repositories. |
| SC-05 | Cross-module write coordination is done by calling the other module's public service method within the caller's transaction scope. |

### 3.9 DTO Design Conventions

| # | Convention |
|:---:|---|
| DT-01 | DTOs are immutable record types with `init`-only properties or constructor-based initialization. |
| DT-02 | DTOs contain only data — no behavior beyond computed convenience properties (e.g., `TotalPages`). |
| DT-03 | DTO property types are primitives, other DTOs, or read-only collections. Never entities. |
| DT-04 | DTO visibility is governed by Module Design §2.7 — cross-module DTOs are public, module-internal DTOs are internal. |
| DT-05 | Enum-typed properties in DTOs use the same enumeration types as the domain (e.g., `SubmittalStatus`), not their string or integer representations. |
| DT-06 | Date/time properties are `DateTimeOffset` for timestamps and `DateOnly` for date-only values, matching the Data Model. |
| DT-07 | DTO property names match the underlying entity property names for predictability. If a DTO is a denormalized projection (e.g., includes `ResponsibleCompanyName` from a joined entity), the property name reflects that clearly. |

### 3.10 Module-Internal Helper Design

| # | Convention |
|:---:|---|
| MH-01 | Module-internal helpers are internal classes in the module's `.Internal` sub-namespace. |
| MH-02 | Helpers are used when logic is shared between multiple methods of the module's service but is not itself a use case. |
| MH-03 | Helpers do not depend on other modules except through the module's own public contracts (the same rules as the service). |
| MH-04 | Examples: `SubmittalNumberGenerator` (internal to Submittals), validation helpers specific to a module's rules, mapping helpers for module-specific projections. |

---

## 4. Cross-Cutting Application Designs

### 4.1 Validation Design

#### 4.1.1 Format Validation (Presentation Layer)

| # | Convention |
|:---:|---|
| VF-01 | Format validation uses DataAnnotations attributes on view models or command input DTOs. |
| VF-02 | Format validation checks: required fields, string length, pattern (e.g., email, specification code format), range (e.g., positive integers). |
| VF-03 | Format validation is declared on the input model, not in the controller body or the service. |
| VF-04 | MVC's automatic model validation surfaces format validation errors to the view. |
| VF-05 | Format validation is not a security boundary — the Application layer does not trust format-validated input and enforces its own checks where required. |

#### 4.1.2 Invariant Validation (Domain Layer)

| # | Convention |
|:---:|---|
| VI-01 | Invariants are enforced inside entity methods and value object constructors. |
| VI-02 | Invariant violations throw domain exceptions (`InvariantViolationException`, `ValueObjectValidationException`). |
| VI-03 | Invariants are enforced before state mutation. An entity method that fails an invariant does not leave the entity in a partially-modified state. |
| VI-04 | Invariants cover: state consistency, value validity, relationship consistency within the entity's own graph. |

#### 4.1.3 Cross-Entity Validation (Application Layer)

| # | Convention |
|:---:|---|
| VC-01 | Cross-entity rules (`CROSS-xxx`) are checked at the Application layer before invoking domain methods that would depend on them. |
| VC-02 | Cross-entity checks use other modules' read contracts. |
| VC-03 | Failures throw domain or application exceptions depending on the nature of the rule. |
| VC-04 | For rules that could be violated by concurrent changes between check and commit, the check is repeated inside the transaction. |

#### 4.1.4 Validation Error Surface and Propagation

| # | Convention |
|:---:|---|
| VE-01 | Format validation errors are surfaced by MVC's model-state mechanism to the view. |
| VE-02 | Invariant and cross-entity violations surface as domain exceptions, mapped to HTTP 400 by the global exception handler. |
| VE-03 | Validation errors are logged at `Warning` level with sufficient context for debugging. |
| VE-04 | User-facing validation messages are user-friendly and do not expose internal implementation details. |

### 4.2 Exception Taxonomy and HTTP Mapping

#### 4.2.1 Domain Exceptions

Defined in the Common module. Raised from Domain, propagated by Application, handled by Presentation.

#### 4.2.2 Application Exceptions

| Exception | Raised when |
|---|---|
| `NotFoundException` | An operation references an entity that does not exist |
| `AuthorizationException` | The caller is not authorized for the requested operation |
| `ConcurrencyConflictException` | A persistence conflict is detected during save |
| `ConflictException` | A non-concurrency business conflict is detected (e.g., duplicate email during user provisioning) |

#### 4.2.3 Infrastructure Exception Surfacing

Infrastructure surfaces two categories of exceptions:

| Category | Surfaced as |
|---|---|
| Persistence-provider exceptions (e.g., `DbUpdateConcurrencyException`) | `ConcurrencyConflictException` (application exception) |
| Infrastructure failures (e.g., file system unavailable) | Propagated as generic `Exception` — the global exception handler maps to HTTP 500 |

**Conventions:**

| # | Convention |
|:---:|---|
| IS-01 | Infrastructure implementations translate persistence-specific exceptions to application exceptions. Application services never catch persistence-provider exceptions. |
| IS-02 | The translation retains the original exception as the inner exception for diagnostics. |
| IS-03 | Infrastructure never swallows exceptions silently. |

#### 4.2.4 HTTP Status Mapping

| Exception category | HTTP status |
|---|---|
| `DomainException` and subclasses | 400 (Bad Request) |
| `NotFoundException` | 404 |
| `AuthorizationException` | 403 |
| `ConcurrencyConflictException` | 409 (Conflict) |
| `ConflictException` | 409 (Conflict) |
| Unhandled `Exception` | 500 (Internal Server Error) |

#### 4.2.5 Global Exception Handling Middleware

| # | Convention |
|:---:|---|
| EH-01 | A single global exception-handling middleware is registered early in the pipeline (before MVC routing). |
| EH-02 | The middleware catches unhandled exceptions, maps them to HTTP status codes per §4.2.4, and renders the appropriate error page or JSON response (based on content negotiation). |
| EH-03 | The middleware logs all unhandled exceptions at `Error` level with full context (request path, user, correlation id). |
| EH-04 | In development, the middleware may include exception details in the response. In production, it never does — it renders a generic error page. |
| EH-05 | The middleware is the only place where exception-to-HTTP-status mapping is implemented. Controllers and services do not translate exceptions to HTTP statuses. |

#### 4.2.6 Concurrency Conflict UX

When a `ConcurrencyConflictException` reaches Presentation:

- The user sees an error page or message explaining that the record was modified by someone else.
- The user is offered a "Reload and retry" action.
- The user's unsaved input is preserved in a form state where possible.

### 4.3 Authorization Enforcement Points (Application Layer)

Authorization is enforced at three levels:

| Level | Responsibility |
|---|---|
| Controller | Coarse-grained authorization via `[Authorize(Policy = "...")]` attributes. Prevents unauthorized requests from reaching Application services. |
| Custom authorization handler | Resource-level rules (e.g., project membership) checked via `IAuthorizationService` from controllers or services. |
| Application service | Final defense-in-depth check before mutation. Reads the current user's role via `ICurrentUserService` and verifies project membership as required. |

**Conventions:**

| # | Convention |
|:---:|---|
| AZ-01 | Every controller action that mutates state declares a required authorization policy via `[Authorize]`. |
| AZ-02 | Application service write methods re-verify authorization before mutation. This is defense-in-depth, not duplication — a bug in the controller's policy does not allow unauthorized state changes. |
| AZ-03 | Authorization failures throw `AuthorizationException` from the Application layer, mapped to HTTP 403. |
| AZ-04 | Authorization checks are logged at `Information` level for successful operations and `Warning` level for failures. |

### 4.4 Logging Conventions

#### 4.4.1 Structured Log Fields

Standard structured fields present on all log entries:

| Field | Description |
|---|---|
| `RequestId` | ASP.NET Core request identifier (from `HttpContext.TraceIdentifier`) |
| `UserId` | Authenticated user identifier (from `ICurrentUserService`) |
| `CorrelationId` | Optional external correlation identifier (for future cross-service tracing) |
| `EntityType` | The type of entity affected by the operation |
| `EntityId` | The identifier of the entity affected |

Business events additionally log:

| Field | Description |
|---|---|
| `Action` | The business operation (e.g., `"SubmittalCreated"`, `"DecisionRecorded"`) |
| `FromState` / `ToState` | Prior and new states for state transitions |

#### 4.4.2 Log Levels per Category

| Level | Usage |
|---|---|
| `Trace` | Extremely detailed, development-only diagnostics |
| `Debug` | Development-only diagnostics; disabled in production |
| `Information` | Business events (submittal created, decision recorded, user logged in) |
| `Warning` | Recoverable anomalies (authorization failures, concurrency conflicts, retries) |
| `Error` | Unhandled exceptions, failures that require attention |
| `Critical` | Failures that indicate a system-level problem (database unavailable) |

#### 4.4.3 Logging Sinks and Configuration

| # | Convention |
|:---:|---|
| LG-01 | Logging uses `Microsoft.Extensions.Logging` abstractions throughout. Application services accept `ILogger<T>` via constructor injection. |
| LG-02 | Console sink is enabled in all environments for basic observability. |
| LG-03 | File sink (rolling) is enabled in staging and production. |
| LG-04 | External sinks (Application Insights, Seq, etc.) are optional and configured at deployment time. |
| LG-05 | Log levels are configurable per category via configuration. |
| LG-06 | Sensitive data (passwords, tokens, security stamps) is never logged. |

### 4.5 Time Abstraction

| # | Convention |
|:---:|---|
| TA-01 | Application services that need the current time obtain it from an injected `TimeProvider` (built-in .NET 8 abstraction) rather than calling `DateTimeOffset.UtcNow` directly. This enables testing and future time-related feature work. |
| TA-02 | Timestamps written to entities are always UTC. Conversion to local time happens only at the Presentation layer if needed. |
| TA-03 | The time is passed as a method parameter to domain entities that need it (per the Domain Model's framework-independence rule). Application services read from `TimeProvider` and pass the value. |
| TA-04 | `TimeProvider.System` is the default implementation. Tests substitute it with a controllable fake. |

---

## 5. Reminder Query Design

### 5.1 Dashboard Query Composition

The dashboard query aggregates data from multiple modules:

- **Submittals module:** overdue reviews, awaiting acknowledgement, awaiting reviewer assignment.
- **Projects module:** projects the user manages.
- **Users module:** (implicit — the current user identity).

The query is orchestrated by `DashboardQueryService`, which depends on the Submittals and Projects modules' query contracts.

### 5.2 Reminder Categories and Query Shapes

| Category | Query shape | Filter |
|---|---|---|
| Overdue reviews | Revisions with `ReturnByDate < today` and status `UnderReview`, where current user is the assigned reviewer | Reviewer = current user |
| Approaching reviews | Revisions with `ReturnByDate` within N days and status `UnderReview`, where current user is the assigned reviewer | Reviewer = current user, `ReturnByDate >= today` and `<= today + N` |
| Awaiting acknowledgement | Submittals with status `AwaitingAcknowledgement` in projects the current user is a member of | Status = `AwaitingAcknowledgement` |
| Awaiting reviewer assignment | Submittals with status `Submitted` in projects the current user manages | Status = `Submitted`, project membership with PM role |

**Conventions:**

| # | Convention |
|:---:|---|
| RQ-01 | Each query executes against the database using the indexes designed for its access pattern. Index definitions are specified in the Data Model and their EF Core configuration is verified in Infrastructure Design. |
| RQ-02 | Queries return DTOs, not entities. |
| RQ-03 | Queries limit results to prevent UI overload (e.g., top 20 per category). |
| RQ-04 | The dashboard service can execute the four queries in parallel (via `Task.WhenAll`) since they are independent reads. |

### 5.3 Cross-Module Read Coordination

The Dashboard module calls:

- `ISubmittalQueryService` for submittal-related reminders.
- `IProjectQueryService` for project context.

The Dashboard module does not call any write services or repositories. It only composes reads.

---

*End of Application Design.*
