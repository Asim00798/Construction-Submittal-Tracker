# ADR-0004: Feature-Based Application Services (No CQRS, No MediatR, No AutoMapper)

| Field | Value |
|---|---|
| **Status** | Accepted (amended 2026-12-01) |
| **Date** | 2026-11-12 |
| **Last amendment** | 2026-12-01 |
| **Decision type** | Architecture |
| **Scope** | How Application operations are organized, dispatched, and shaped |
| **Related** | ADR-0001, ADR-0003, ADR-0013, ADR-0019 |

---

## Amendment Note

This ADR was originally accepted on 2026-11-12 with rule 1 stating that a feature service "contains both reads and writes." That rule has been amended: **feature services handle writes only.** Reads are served by query contracts injected directly into controllers. The core decision — no CQRS, no MediatR, no AutoMapper — is unchanged. See Amendment History at the end for the rationale and the exact scope of the change.

---

## Decision Drivers

- Application code must be traceable end-to-end without framework indirection.
- Application must remain testable without mocking a dispatcher.
- At this project's scale (~15 use cases), the ceremony of CQRS or a mediator pipeline does not earn its cost.

## Context

Application services orchestrate use cases. Four questions arise about their shape:

1. **Granularity** — one service per module, or one service per use case?
2. **Read/write organization** — one service handling both, or separate read and write models (CQRS)?
3. **Dispatch** — controllers inject the service directly, or send through a mediator (MediatR)?
4. **Mapping** — explicit code, or a reflection-based mapper (AutoMapper)?

ADR-0001 constrains Application to depend only on Domain. ADR-0003 gives Application persistence contracts. This ADR decides the shape of the services that consume those contracts.

## Decision

In this project, "feature-based" means module-aligned — one service per module (Submittals, Projects, Users, SpecSections, Companies, Dashboard). It does not mean vertical slice, which organizes by user-facing capability and is a different structural concern.

Four rules:

1. **One service per module, containing write operations only.** Each write method enforces cross-aggregate rules, invokes the corresponding domain method, and commits the transaction via the unit of work. The feature service is the module's write surface. **Read operations are served by `I<Entity>QueryService` contracts** (ADR-0003), injected directly into controllers and consumed by other modules. The Dashboard module has no write operations and therefore no feature service; its public surface is `IDashboardQueryService`.

   > *Amended 2026-12-01: was "containing both reads and writes; reads delegate to query contracts."*

2. **No CQRS split.** Read operations do not live on a separate "read model" or route through a separate handler pipeline. They are ordinary query-contract methods that return DTOs. Write operations do not use command objects — they are plain methods on the feature service with typed parameters. The split between reads and writes in this ADR is a **contract-level split** (who owns which method), not a **CQRS split** (separate models, separate storage, separate pipeline). No command/query objects, no separate write store, no event-sourced projections.

   > *Amended 2026-12-01: was "reads and writes live on the same service." That wording obscured the distinction between "contract-level split" (what this project does) and "CQRS split" (what it rejects).*

3. **No dispatcher.** Controllers inject the service interface and call methods directly. `_submittalsService.SubmitRevisionAsync(...)`, not `_mediator.Send(new SubmitRevisionCommand(...))`. Unchanged.

4. **No mapping library.** Mapping between entities and DTOs is either projected directly in the query contract (EF Core `.Select(...)`) or written explicitly in a static method. No reflection-based mapper. Unchanged.

These four rules are bundled in one ADR because they reflect the same principle: **direct, visible code over framework indirection.** Each is independently evaluated below.

**Rejected variants:** one service per use case (fragments the module's public surface); CQRS (the domain is not read-heavy enough to justify separate read models, separate write storage, or a dispatcher); MediatR dispatcher (hides which code runs behind a `Send()` call); AutoMapper (fails at runtime, not compile time, and resists grep).

**Explicit non-goal:** this ADR does not place reads and writes on the same C# interface. That was the original 2026-11-12 wording, and it produced 1:1 duplicated read methods on feature services. Reads live on query contracts; writes live on feature services. Controllers inject both.

---

## Alternatives Considered

### One Service per Use Case

Each use case gets its own class — `CreateSubmittalService`, `SubmitRevisionService`, `AcknowledgeService`, and so on.

**Not chosen.** Legitimate in CQRS architectures where each operation is a self-contained pipeline. In this project it would fragment the module's public surface — Submittals alone would have a dozen services, and "where is submit submittal handled?" becomes a lookup. One service per module groups related write operations and exposes the module's write capabilities in a single interface. If a module's service grows beyond maintainable size, split by **sub-concern** (e.g., a separate `SubmittalRevisionService`), never by use case or by read/write.

### CQRS

Separate write operations (commands) from read operations (queries), often with separate models for each, separate handlers per operation, and sometimes separate storage.

**Not chosen.** CQRS is valuable when reads dramatically outnumber writes, when the read model genuinely diverges from the write model (denormalized views, cross-aggregate projections, complex joins), or when read/write storage is independently scaled.

This project's domain is write-heavy in **complexity** (the state machine and its invariants are the entire reason the application exists), and its reads are **simple projections** already served by query contracts (ADR-0003) returning DTOs. Full CQRS would double the service count, add two-model maintenance, and require separate write storage or event-sourced projections — none of which this domain needs.

> **Important distinction:** the amendment to rule 1 (separating read contracts from write contracts) is **not** CQRS. It separates C# interfaces, not models. Both interfaces operate on the same entity graph, the same `DbContext`, the same database. CQRS separates the underlying models, often the storage, and always the dispatching mechanism.

If read models later diverge significantly (e.g., a dashboard requires joins across five modules that match no entity), CQRS becomes worth evaluating for that specific view — not as a project-wide decision.

### MediatR Dispatcher

Controllers send commands and queries to a mediator, which routes them to handlers.

**Not chosen.** MediatR provides clean separation and pipeline behaviors for cross-cutting concerns. At this project's scale — roughly fifteen *write* use cases, plus an equal number of read queries — the benefits do not justify a framework dependency plus dispatcher indirection. Controllers inject `ISubmittalsService` for writes and `ISubmittalQueryService` for reads directly, so the dependency is visible in the controller's constructor.

Cross-cutting concerns that MediatR pipelines would centralize (validation, logging, authorization) already live in their natural places: validation on view models, logging via `ILogger<T>`, authorization via attributes and handlers. If the project later needs consistent behavior across all use cases — an audit pipeline, a transaction pipeline — MediatR becomes worth reconsidering.

### AutoMapper

Map between domain entities and DTOs via reflection and convention.

**Not chosen.** Where mapping exists in this project, it is small: query contracts project directly via EF Core `.Select(...)`, and entity-to-DTO conversion in details views is five to ten lines of explicit code. AutoMapper's value — reducing repetitive mapping — is marginal against that baseline. It introduces costs that outweigh that value: reflection fails at runtime rather than compile time when types drift, and "where is `Submittal.Title` mapped?" becomes a convention-based lookup rather than a grep for an explicit method call. The project prefers compile-time safety and explicit traceability.

---

## Rationale

The four rules reflect the same principle as ADR-0001 and ADR-0003: **prefer direct, visible code over framework indirection.** A controller invoking a write service method can be read top-to-bottom by a developer who has never seen the codebase. A test injecting the service interface knows exactly what will run. A mapping method names every field explicitly. The Application layer reads as plain code, with no framework conventions to learn before understanding a use case.

The split between write services and query services follows the same principle. A reader looking at a controller's constructor sees exactly what it needs:

```csharp
public CompaniesController(
    ICompaniesService writes,           // write operations
    ICompanyQueryService reads)         // read operations
```
