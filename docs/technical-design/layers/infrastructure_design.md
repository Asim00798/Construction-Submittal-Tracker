# Infrastructure Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Infrastructure Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.1 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Data Model v1.1, Domain Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 5 of 8 |

---

## 1. What Is Infrastructure Design?

Infrastructure implements the Application layer's persistence contracts. It is the only layer that references EF Core, SQL Server, and the persistence machinery. It owns the `DbContext`, the entity configurations, the migrations, and the concrete implementations of the repository, query, and unit-of-work contracts.

### What Infrastructure Design does not cover

- Composition root, middleware pipeline, startup sequence, health check registration — Presentation Design. These concerns live in `Program.cs`, which is a Web-layer file, and describe how the whole application is assembled.
- Authentication, identity management, and authorization — Security Design.
- File storage (contract behavior, implementation, upload/download flows) — File Storage Design. The contract is defined in Application Design; the implementation lives there.
- Application-layer patterns (feature services, cross-entity rule enforcement, exception taxonomy) — Application Design.
- Domain-layer patterns (entities, value objects, invariants, state machines) — Domain Design.

Infrastructure Design specifies how the persistence machinery works and how Infrastructure itself is registered into the DI container.

---

## 2. DbContext Design

`SubmittalTrackerDbContext` — the single EF Core `DbContext` for the application.

| # | Convention |
|:---:|---|
| DC-01 | One `DbContext` class in Infrastructure, containing all entity sets. |
| DC-02 | The `DbContext` is `sealed`. |
| DC-03 | Each entity set is exposed as `DbSet<T>` but is internal to Infrastructure — not accessible from Application. Internal Domain entities (e.g., `StatusTransition`) are materialized via `[InternalsVisibleTo("SubmittalTracker.Infrastructure")]` on the Domain assembly (see Module Design §2.9). |
| DC-04 | The `OnModelCreating` override applies all `IEntityTypeConfiguration<T>` implementations via `ApplyConfigurationsFromAssembly`. |
| DC-05 | The `DbContext` is registered with scoped lifetime, matching the request scope. |
| DC-06 | The `DbContext` is not exposed via any Application-layer contract. Application only sees repository, query, and unit-of-work contracts. |

---

## 3. Entity Configuration Conventions

Each entity has a corresponding `IEntityTypeConfiguration<T>` class in `Infrastructure/Persistence/Configurations/`.

| # | Convention |
|:---:|---|
| EC2-01 | Configurations use the Fluent API exclusively. No data annotations on domain entities. |
| EC2-02 | Table name, schema, column names, and column types match the Data Model Document exactly. |
| EC2-03 | Primary keys, foreign keys, unique constraints, and check constraints are declared explicitly, matching the Data Model. |
| EC2-04 | Indexes are declared explicitly, matching the Data Model's index definitions. |
| EC2-05 | Enum properties are configured with `.HasConversion<string>()` to store their string representation. |
| EC2-06 | RowVersion properties are configured with `.IsRowVersion()` for optimistic concurrency. |
| EC2-07 | Value object mappings use `.OwnsOne()` for composite value objects or `.HasConversion()` for single-property value objects, as specified in §4. |
| EC2-08 | Nullable reference types and nullable value types are configured to match the Data Model's nullability. |

---

## 4. Value Object Mapping Patterns

| Value Object | Mapping approach |
|---|---|
| `SubmittalNumber` | Two-column mapping: `NumberSpecSectionCode` (string) + `NumberSequence` (int). A single property on the entity (`Submittal.Number`) maps to both columns via a custom mapping (`.Property(s => s.Number)` with `.HasConversion<...>()` or `.OwnsOne()`). |
| `SpecSectionCode` | Single-column mapping: `.Property(s => s.Code).HasConversion(v => v.Value, v => new SpecSectionCode(v))`. Column type `NVARCHAR(8)`. |
| `FileReference` | `.OwnsOne()` with nested columns inside the entity's table (see Data Model §7.2). |

**Conventions:**

| # | Convention |
|:---:|---|
| VM-01 | Value objects that map to a single column use `.HasConversion<TProvider>()`. |
| VM-02 | Value objects that map to multiple columns use `.OwnsOne()` with individual property mappings. |
| VM-03 | Conversion functions are total — every valid value object maps to a valid column value, and every valid column value maps back to a valid value object. If the database could contain a value that is invalid for the value object, the conversion throws on materialization (fail-fast). |

---

## 5. Enumeration Persistence

| # | Convention |
|:---:|---|
| EP-01 | All enums are stored as their string representation (`NVARCHAR`), matching the Data Model. |
| EP-02 | Enum conversion is configured per-property: `.HasConversion<string>()`. |
| EP-03 | Enum string values in the database match the C# enum names exactly (e.g., `SubmittalStatus.Approved` maps to `"Approved"`). |
| EP-04 | A check constraint on the database enforces that the column contains only valid enum string values (per Data Model §5.2). |

---

## 6. Concurrency Token Configuration

| # | Convention |
|:---:|---|
| CT-01 | Entities with `RowVersion` (per Data Model §7.4 EX-06) configure it via `.Property(e => e.RowVersion).IsRowVersion()`. |
| CT-02 | The `RowVersion` property on the entity is `byte[]` (EF Core's default concurrency token type). |
| CT-03 | When a `DbUpdateConcurrencyException` is thrown during `SaveChanges`, the persistence implementation catches it, wraps it in `ConcurrencyConflictException`, and rethrows. |
| CT-04 | The original exception is preserved as the inner exception. |

---

## 7. Repository Implementation Pattern

Each repository contract has one implementation class in `Infrastructure/Persistence/Repositories/<Module>/`.

| # | Convention |
|:---:|---|
| RI-01 | The implementation is `internal` — not accessible from Application. |
| RI-02 | The implementation wraps the `DbContext` and uses its `DbSet`s. |
| RI-03 | `GetByIdAsync` uses `.Include()` / `.ThenInclude()` to eagerly load the entity graph as specified by the repository contract's documentation. It uses `.AsTracking()` (default) so the entity can be mutated. |
| RI-04 | `Add` invokes `_dbContext.<Entity>.Add(entity)` and returns. The actual write occurs when the unit of work commits. |
| RI-05 | `Remove` invokes `_dbContext.<Entity>.Remove(entity)`. |
| RI-06 | Repositories do not call `SaveChangesAsync` — that is the unit-of-work contract's responsibility. |
| RI-07 | Repositories do not own transaction boundaries. |

---

## 8. Query Implementation Pattern

Each query contract has one implementation class in `Infrastructure/Persistence/Queries/<Module>/`.

| # | Convention |
|:---:|---|
| QI-01 | The implementation is `internal`. |
| QI-02 | Queries use LINQ projections directly into DTOs (`.Select(...)`). Entities are not materialized for reads. |
| QI-03 | Queries use `.AsNoTracking()` for read-only operations. |
| QI-04 | List queries apply filter clauses conditionally (skip filter clauses for `null` filter values). |
| QI-05 | Paged queries apply `.OrderBy(...)`, `.Skip(...)`, `.Take(...)`, and separately execute a `.CountAsync(...)` for `TotalCount`. The two queries share filter criteria. |
| QI-06 | Queries do not expose `IQueryable` to Application. Execution happens inside the implementation. |
| QI-07 | Queries use the indexes designed in the Data Model (see §12.5 for verification approach). |

---

## 9. Unit-of-Work Implementation

`UnitOfWork : IUnitOfWork` in `Infrastructure/Persistence/`.

| # | Convention |
|:---:|---|
| UWI-01 | The implementation is `internal` (accessed only via the public `IUnitOfWork` interface). |
| UWI-02 | `SaveChangesAsync` calls `_dbContext.SaveChangesAsync(ct)`. |
| UWI-03 | `ExecuteInTransactionAsync` obtains an execution strategy from `_dbContext.Database.CreateExecutionStrategy()` and runs the operation within `strategy.ExecuteAsync(...)`. Inside the strategy, it opens a transaction via `_dbContext.Database.BeginTransactionAsync(ct)`. |
| UWI-04 | On success, the transaction commits. On exception, the transaction rolls back and the exception is rethrown. |
| UWI-05 | `DbUpdateConcurrencyException` thrown during commit is caught, wrapped in `ConcurrencyConflictException`, and rethrown. |
| UWI-06 | The unit of work shares the `DbContext` scope with the repository implementations. |

---

## 10. Database Implementation Design

### 10.1 Schema and Naming Conventions

| # | Convention |
|:---:|---|
| SN-01 | All tables use PascalCase names matching the Data Model. |
| SN-02 | All columns use PascalCase matching the entity property names. Foreign key columns match `<Entity>Id` (e.g., `ProjectId`, `SubmittalId`). |
| SN-03 | Primary keys are `Guid` columns named `<Entity>Id` (e.g., `SubmittalId`, `ProjectId`). |
| SN-04 | Foreign key columns end with `Id` and match the referenced entity's primary key name (e.g., `ProjectId` references `Projects.ProjectId`). |
| SN-05 | Boolean columns use `BIT`. |
| SN-06 | Timestamps use `DATETIMEOFFSET(7)`. Date-only values use `DATE`. |
| SN-07 | Enum columns use `NVARCHAR(n)` with the length accommodating the longest enumeration value. |
| SN-08 | RowVersion columns use `ROWVERSION`. |

### 10.2 Constraint Application

#### 10.2.1 Primary Keys

- All primary keys are `UNIQUEIDENTIFIER`, configured via `.HasKey(...)`.
- Primary key generation uses `NEWSEQUENTIALID()` via SQL Server default constraints (configured via `.HasDefaultValueSql("NEWSEQUENTIALID()")`).
- Composite primary keys (join tables) are configured via `.HasKey(e => new { e.X, e.Y })`.

#### 10.2.2 Foreign Keys

- Foreign keys are configured explicitly via `.HasOne(...).WithMany(...).HasForeignKey(...)`.
- Cascade delete behaviors match the Data Model §4.4.
- Referential integrity is enforced at the database level via the constraint.

#### 10.2.3 Unique Constraints

- Unique constraints are configured via `.HasIndex(...).IsUnique()`.
- Business identifiers (e.g., `Projects.Number`, `Submittals.ProjectId` + `NumberSpecSectionCode` + `NumberSequence`) have unique constraints matching the Data Model.

#### 10.2.4 Check Constraints

- Check constraints are configured via `.ToTable(t => t.HasCheckConstraint(name, sql))`.
- All check constraints from Data Model §5.2 are implemented.
- Constraint names follow the pattern `CK_<Table>_<Description>` (e.g., `CK_Submittals_NumberSequence`).

#### 10.2.5 Not-Null Constraints

- Not-null constraints follow the Data Model's nullability specification.
- Enforced via nullable reference types in C# combined with `.IsRequired()` configuration where the type system does not enforce non-nullness.
- Nullable columns are explicitly `.IsRequired(false)` in configuration, or the property type is nullable.

### 10.3 Index Implementation

#### 10.3.1 Clustered Indexes

- Primary keys are clustered by default (SQL Server default for `UNIQUEIDENTIFIER` primary keys).
- No additional clustered indexes are added.

#### 10.3.2 Non-Clustered Indexes

- All non-clustered indexes from Data Model §6 are configured via `.HasIndex(...)`.
- Covering columns are specified via `.IncludeProperties(...)`.
- Index names follow the Data Model's names (e.g., `IX_Submittals_Project_Status`).

#### 10.3.3 Filtered Indexes

- Filtered indexes (e.g., `IX_Reviews_Reviewer_Undecided`) are configured via `.HasFilter("<condition>")`.
- Filter conditions match the Data Model's filter definitions exactly.

### 10.4 Delete and Update Behaviors

| Entity | Delete behavior |
|---|---|
| Revisions, SubmittalDocuments, Reviews, Acknowledgements, ReturnByOverrides, ReviewReassignments, StatusTransitions | Cascade delete from parent |
| ProjectSpecSections, ProjectMemberships | Cascade delete from Project |
| Submittals (from Project) | Restrict — projects cannot be deleted while they contain submittals |
| Users (as any FK) | Restrict — users are never deleted, only deactivated |

**Conventions:**

| # | Convention |
|:---:|---|
| DB-01 | Delete behaviors are declared explicitly in entity configurations via `.OnDelete(DeleteBehavior.Cascade)` or `.OnDelete(DeleteBehavior.Restrict)`. |
| DB-02 | Cascade delete on `StatusTransitions` is configured only from the Submittal parent, not from Revision (per Data Model §4.4). |
| DB-03 | No soft deletes. Terminal states (`Rejected`, `Closed`, etc.) handle "logical deletion." |

### 10.5 Audit Columns and Timestamps

| Column | Configured for |
|---|---|
| `CreatedAt` | All entities with creation timestamps |
| `CreatedByUserId` | Entities that track the creating user |
| `SubmittedAt`, `DecidedAt`, `ClosedAt`, etc. | Entities and states requiring event timestamps |

**Conventions:**

| # | Convention |
|:---:|---|
| AC-01 | Timestamp columns are `DATETIMEOFFSET(7)`, storing UTC. |
| AC-02 | Creation timestamps are set by the entity's factory method, not by database defaults. |
| AC-03 | Database defaults for `CreatedAt` are configured as a safety net, but the entity sets the value explicitly. |
| AC-04 | Update timestamps (where applicable) are set by the entity's mutation methods. |

### 10.6 Concurrency Token Implementation

- `RowVersion` columns are `ROWVERSION` type, auto-generated by SQL Server.
- Configured via `.Property(e => e.RowVersion).IsRowVersion()`.
- EF Core automatically includes the row version in `UPDATE` and `DELETE` `WHERE` clauses.
- Conflicts surface as `DbUpdateConcurrencyException`, translated by the unit of work to `ConcurrencyConflictException`.

### 10.7 Transaction Management

#### 10.7.1 Transaction Scope and Isolation

- Default isolation level: `READ COMMITTED` (SQL Server default).
- Explicit transaction scope is managed by the unit of work.
- Transactions are per-request; no long-running transactions.
- Transaction duration is minimized — no external I/O inside a transaction beyond the file save (see File Storage Design for the partial-failure pattern).

#### 10.7.2 Retry-Safe Transaction Patterns

- When `EnableRetryOnFailure` is configured on the SQL Server provider, explicit transactions must be wrapped in an execution strategy.
- The unit of work's `ExecuteInTransactionAsync` implementation handles the execution strategy.
- The execution strategy retries on transient failures (connection failures, deadlock victims, etc.).
- Non-transient failures (constraint violations, business rule violations) are not retried.

#### 10.7.3 Cross-Module Transaction Behavior

- When one module's service invokes another module's service within its own transaction, both operations participate in the same database transaction via the shared `DbContext` scope.
- If either operation throws, the entire transaction rolls back — no partial state.
- Cross-module reads (via query contracts) participate in the same `DbContext` and see the transaction's current state (uncommitted changes from earlier in the transaction are visible).

### 10.8 Migration Sequencing

- Migrations are applied sequentially, in the order they were created.
- Each migration must be applied before the next; EF Core's `__EFMigrationsHistory` table tracks applied migrations.
- Migrations are idempotent when re-run (EF Core handles this).
- Schema changes that break existing data are handled via multi-migration sequences:
  1. Add new column (nullable or with default).
  2. Backfill data via a data migration.
  3. Make column required (if applicable).

### 10.9 Schema Versioning and Deployment Coordination

- The database schema version is the set of migrations applied. No separate version number.
- Migration application is an explicit deployment step:

  ```bash
  dotnet ef database update --project SubmittalTracker.Infrastructure --startup-project SubmittalTracker.Web --connection "<connection-string>"
  ```

- Migration status verification at application startup is owned by Presentation Design (it's a startup concern).

---

## 11. Migration Tooling Setup

| # | Convention |
|:---:|---|
| MT-01 | Migrations live in `Infrastructure/Persistence/Migrations/`. |
| MT-02 | Migrations are generated via the EF Core CLI targeting the Infrastructure project with the Web project as the startup project. |
| MT-03 | The `MigrationsAssembly` option in `DbContextOptions` points to the Infrastructure assembly. |
| MT-04 | Migrations are not auto-applied at startup. They are applied as an explicit deployment step. |
| MT-05 | Each migration is named descriptively (e.g., `AddReviewReassignments`, `AddSubmittalAuditIndexes`). |
| MT-06 | Migrations are never edited after being applied to any environment. Schema changes are made via new migrations. |

---

## 12. Data Access and Performance Patterns

### 12.1 Query Projection Conventions

| # | Convention |
|:---:|---|
| QP-01 | Read queries project directly into DTOs via `.Select(...)`. Entity materialization is not used for reads. |
| QP-02 | Projections include only the fields the DTO needs. |
| QP-03 | Joins across entities within the same module (e.g., `Submittal` → `Revision`) are performed in the projection via navigation properties. |
| QP-04 | Joins across modules are not performed in a single query. Cross-module data is composed at the Application layer via multiple queries against different modules' contracts. |

### 12.2 Tracking vs. No-Tracking Decisions

| # | Convention |
|:---:|---|
| TT-01 | Read-only queries use `.AsNoTracking()`. |
| TT-02 | Write-path repository loads use tracking (the default). |
| TT-03 | Query contracts always use `.AsNoTracking()`. |
| TT-04 | Dashboard queries use `.AsNoTracking()`. |

### 12.3 Entity Graph Loading Conventions

| # | Convention |
|:---:|---|
| EL-01 | Repository loads include the entire entity graph needed for the operation. `.Include()` / `.ThenInclude()` are used for owned children. |
| EL-02 | Repository methods document the expected graph in their XML doc comment (e.g., "loads the submittal with its revisions, reviews, and audit records"). |
| EL-03 | Application services do not perform additional `.Include()` calls — they receive the fully loaded graph. |
| EL-04 | Split queries (`.AsSplitQuery()`) are used when `.Include()` chains would cause Cartesian explosion. |

### 12.4 Pagination Implementation

| # | Convention |
|:---:|---|
| PI-01 | Pagination is applied at the query level via `.Skip((page - 1) * pageSize).Take(pageSize)`. |
| PI-02 | Total count is computed via a separate `.CountAsync()` call sharing the same filter criteria. |
| PI-03 | Ordering is mandatory for paged queries — the ordering clause is applied before `.Skip()` / `.Take()`. |
| PI-04 | Page size is capped at 100 to prevent abuse. |
| PI-05 | The paged result type (defined in Application Design §2.8) computes `TotalPages`, `HasPrevious`, `HasNext` from the returned values. |

### 12.5 Index Usage Verification

| # | Convention |
|:---:|---|
| IV-01 | Query plans for critical queries (dashboard, overdue, submittal list, audit history) are inspected during development to confirm index usage. |
| IV-02 | If a query does not use its intended index, either the query is rewritten or an index is added. |
| IV-03 | Index usage is reviewed during performance tuning (post-implementation, based on production data). |
| IV-04 | Statistics are monitored for skew. Autogenerated statistics are used in v1; sampled statistics are considered if specific columns develop skewed distributions. |

---

## 13. Persistence Service Registration

Infrastructure provides a DI registration extension method that the composition root (owned by Presentation Design) invokes. This document specifies what the extension method registers and with what lifetimes; the composition root's own structure and invocation order are specified in Presentation Design.

### 13.1 Persistence Registration Extension

| # | Convention |
|:---:|---|
| PS-01 | Infrastructure exposes a single `AddPersistence(this IServiceCollection, IConfiguration)` extension method that registers all persistence-related services. |
| PS-02 | The method registers the `DbContext`, all repository implementations, all query implementations, and the unit of work. |
| PS-03 | The method is the only public entry point of Infrastructure's persistence registration. Individual services are not registered by the caller. |
| PS-04 | Identity and file-storage registration are separate extension methods owned by Security Design and File Storage Design respectively; Infrastructure does not aggregate them in v1 (the composition root invokes each layer's extension method). |

### 13.2 Persistence Lifetime Choices

| Service category | Lifetime | Rationale |
|---|---|---|
| `SubmittalTrackerDbContext` | Scoped | Per-request; matches the unit-of-work scope |
| Repository implementations | Scoped | Wrap the `DbContext`; must share its scope |
| Query implementations | Scoped | Same |
| `IUnitOfWork` | Scoped | Shares the `DbContext` scope |

Lifetimes for feature services (Application Design), Identity services (Security Design), and file storage (File Storage Design) are specified in their respective documents.

### 13.3 Persistence Configuration Registration

| # | Convention |
|:---:|---|
| PC2-01 | The connection string is read from `ConnectionStrings:DefaultConnection` via `IConfiguration`. |
| PC2-02 | The `DbContext` is registered via `AddDbContext<SubmittalTrackerDbContext>` with the SQL Server provider (`UseSqlServer`). |
| PC2-03 | The migrations assembly is set to `"SubmittalTracker.Infrastructure"` via `MigrationsAssembly`. |
| PC2-04 | Retry on transient failures is enabled via `EnableRetryOnFailure(maxRetryCount: 5)`. |
| PC2-05 | Connection string is validated at startup; missing or malformed connection strings fail startup (fail-fast). Configuration validation is invoked by the composition root (Presentation Design). |
| PC2-06 | In development, the connection string comes from user secrets or `appsettings.Development.json`. In staging and production, from environment variables or cloud secret storage. |

**Configuration keys owned by this document:**

- `ConnectionStrings:DefaultConnection`

**Keys for other concerns are owned by their respective documents:**

- Identity keys — Security Design.
- File Storage keys — File Storage Design.
- Logging keys — Application Design.
- Reminder keys — Application Design.

---

## 14. Solution Structure and Build Configuration

### 14.1 Solution Layout

```text
SubmittalTracker.sln
├── src/
│   ├── SubmittalTracker.Domain/
│   ├── SubmittalTracker.Application/
│   ├── SubmittalTracker.Infrastructure/
│   └── SubmittalTracker.Web/
├── .editorconfig
├── .gitignore
├── Directory.Build.props
└── README.md
```

### 14.2 Project References

| Project | References |
|---|---|
| `SubmittalTracker.Domain` | (none) |
| `SubmittalTracker.Application` | `SubmittalTracker.Domain`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions` |
| `SubmittalTracker.Infrastructure` | `SubmittalTracker.Application`, `SubmittalTracker.Domain`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` |
| `SubmittalTracker.Web` | `SubmittalTracker.Application`, `SubmittalTracker.Infrastructure`, ASP.NET Core framework reference |

**Enforcement:**

- Domain has zero project references and zero packages.
- Application has no reference to Infrastructure.
- Application has no reference to any ASP.NET Core package.
- No circular references.

### 14.3 Package Inventory

**Domain:** no packages.

**Application:**

- `Microsoft.Extensions.Logging.Abstractions`
- `Microsoft.Extensions.DependencyInjection.Abstractions`

**Infrastructure:**

- `Microsoft.EntityFrameworkCore.SqlServer`
- `Microsoft.EntityFrameworkCore.Design`
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore`

**Web:**

- ASP.NET Core framework reference (implicit from `Microsoft.NET.Sdk.Web`)
- No additional packages required (Razor, MVC, Identity all built-in)

### 14.4 Target Framework and Language Version

| Setting | Value |
|---|---|
| Target Framework | `net8.0` |
| Language Version | 12.0 |
| Nullable Reference Types | Enabled |
| Implicit Usings | Enabled |

### 14.5 Build Configuration

| # | Convention |
|:---:|---|
| BC-01 | `TreatWarningsAsErrors` is enabled on Domain and Application projects. |
| BC-02 | `AnalysisLevel` is set to `latest-recommended` on all projects. |
| BC-03 | `EnforceCodeStyleInBuild` is enabled. |
| BC-04 | Debug builds generate full PDBs; Release builds generate PDBs for stack traces in production logs. |

### 14.6 Code Analysis and Analyzer Configuration

| # | Convention |
|:---:|---|
| AN-01 | The .NET SDK's built-in analyzers are enabled (default with `AnalysisLevel`). |
| AN-02 | `.editorconfig` configures style rules consistently across the solution. |
| AN-03 | Nullable reference type violations are errors (not warnings). |
| AN-04 | Async methods are preferred everywhere; `async void` is prohibited (except for event handlers, which don't exist in this app). |

### 14.7 Project-Level Configuration Files

| File | Purpose |
|---|---|
| `.editorconfig` | Style and analyzer rules |
| `Directory.Build.props` | Shared build settings (TargetFramework, Nullable, AnalysisLevel) |
| `.gitignore` | Standard .NET ignores plus local user files |
| `appsettings.json` | Base configuration (default values) |
| `appsettings.Development.json` | Development overrides |
| `appsettings.Production.json` | Production overrides (secrets referenced from environment) |

### 14.8 Development Environment Specifications

| # | Convention |
|:---:|---|
| DE-01 | .NET 8 SDK or later is required. |
| DE-02 | SQL Server 2019 or later (or LocalDB for development). |
| DE-03 | Development database is created via `dotnet ef database update`. |
| DE-04 | User secrets are used for local development connection strings. |
| DE-05 | IDE: Visual Studio 2022 or JetBrains Rider (both support .NET 8 fully). |

---

*End of Infrastructure Design.*
