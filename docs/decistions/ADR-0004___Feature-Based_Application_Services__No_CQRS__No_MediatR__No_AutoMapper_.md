# ADR-0004: Feature-Based Application Services (No CQRS, No MediatR, No AutoMapper)

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** How Application operations are organized, dispatched, and shaped  
**Related:** ADR-0001, ADR-0003, ADR-0013

**Decision drivers:**

- Application code must be traceable end-to-end without framework indirection.

- Application must remain testable without mocking a dispatcher.

- At this project's scale (~15 use cases), the ceremony of CQRS or a mediator pipeline does not earn its cost.

## Context

Application services orchestrate use cases. Four questions arise about their shape:

1.  **Granularity** — one service per module, or one service per use case?

2.  **Read/write organization** — one service handling both, or separate read and write models (CQRS)?

3.  **Dispatch** — controllers inject the service directly, or send through a mediator (MediatR)?

4.  **Mapping** — explicit code, or a reflection-based mapper (AutoMapper)?

ADR-0001 constrains Application to depend only on Domain. ADR-0003 gives Application persistence contracts. This ADR decides the shape of the services that consume those contracts.

## Decision

In this project, **"feature-based" means module-aligned** — one service per module (Submittals, Projects, Users, SpecSections, Companies, Dashboard). It does not mean vertical slice, which organizes by user-facing capability and is a different structural concern.

Four rules:

1.  **One service per module**, containing both reads and writes for that module's concepts. Reads delegate to query contracts; writes delegate to repositories and the unit of work.

2.  **No CQRS split** — reads and writes live on the same service. Methods take typed parameters directly, not command/query objects. Read methods return DTOs; write methods return result objects or Task.

3.  **No dispatcher** — controllers inject the service interface and call methods directly. \_submittalsService.SubmitRevisionAsync(...), not \_mediator.Send(new SubmitRevisionCommand(...)).

4.  **No mapping library** — mapping between entities and DTOs is either projected directly in the query contract (EF Core .Select(...)) or written explicitly in a static method. No reflection-based mapper.

These four rules are bundled in one ADR because they reflect the same principle: **direct, visible code over framework indirection.** Each is independently evaluated below.

**Rejected variants:** one service per use case (fragments the module's public surface); CQRS split (the domain is not read-heavy enough to justify separate models); MediatR dispatcher (hides which code runs behind a Send() call); AutoMapper (fails at runtime, not compile time, and resists grep).

## Alternatives Considered

**One service per use case**

Each use case gets its own class — CreateSubmittalService, SubmitRevisionService, AcknowledgeService, and so on.

**Not chosen.** Legitimate in CQRS architectures where each operation is a self-contained pipeline. In this project it would fragment the module's public surface — Submittals alone would have a dozen services, and "where is submit submittal handled?" becomes a lookup. One service per module groups related operations and exposes the module's capabilities in a single interface. If a module's service grows beyond maintainable size, split by **sub-concern** (e.g., a separate SubmittalRevisionService), never by use case or by read/write.

**CQRS**

Separate write operations (commands) from read operations (queries), often with separate models for each.

**Not chosen.** The strongest of the four alternatives. CQRS is valuable when reads dramatically outnumber writes, or when the read model genuinely diverges from the write model (denormalized views, cross-aggregate projections, complex joins). This project's domain is write-heavy — the entire purpose is state transitions — and reads are already served by query contracts (ADR-0003) returning DTOs. Full CQRS would double the service count and add two-model maintenance for a benefit the domain does not need. If read models later diverge significantly (e.g., a dashboard requires joins across five modules that match no entity), CQRS becomes worth evaluating for that specific view — not as a project-wide decision.

**MediatR dispatcher**

Controllers send commands and queries to a mediator, which routes them to handlers.

**Not chosen.** MediatR provides clean separation and pipeline behaviors for cross-cutting concerns. At this project's scale — roughly fifteen use cases — the benefits do not justify a framework dependency plus dispatcher indirection. Controllers inject ISubmittalsService directly, so the dependency is visible in the controller's constructor. Cross-cutting concerns that MediatR pipelines would centralize (validation, logging, authorization) already live in their natural places: validation on view models, logging via ILogger\<T\>, authorization via attributes and handlers. If the project later needs consistent behavior across all use cases — an audit pipeline, a transaction pipeline — MediatR becomes worth reconsidering.

**AutoMapper**

Map between domain entities and DTOs via reflection and convention.

**Not chosen.** Where mapping exists in this project, it is small: query contracts project directly via EF Core .Select(...), and entity-to-DTO conversion in details views is five to ten lines of explicit code. AutoMapper's value — reducing repetitive mapping — is marginal against that baseline. It introduces costs that outweigh that value: reflection fails at runtime rather than compile time when types drift, and "where is Submittal.Title mapped?" becomes a convention-based lookup rather than a grep for an explicit method call. The project prefers compile-time safety and explicit traceability.

## Rationale

The four rules reflect the same principle as ADR-0001 and ADR-0003: **prefer direct, visible code over framework indirection.** A controller invoking a service method can be read top-to-bottom by a developer who has never seen the codebase. A test injecting the service interface knows exactly what will run. A mapping method names every field explicitly. The Application layer reads as plain code, with no framework conventions to learn before understanding a use case.

## Consequences

### Positive

- A use case is a single service method — direct to read, direct to test, direct to trace from the controller.

- Controller dependencies are visible in the constructor signature.

- Mapping errors surface at compile time, not runtime.

- Application has no framework packages beyond what ADR-0003 requires.

### Negative

- Services grow as use cases accumulate — a module with twenty use cases has a twenty-method service. Mitigation: split by sub-concern when the service exceeds maintainable size, never by read/write or by use case.

- Cross-cutting concerns are handled per-service, not via a pipeline. Mitigation: shared helper classes for common patterns; the concerns are few at this scale.

- No structural enforcement separates reads from writes. Mitigation: convention — reads use query contracts, writes use repositories and the unit of work — reinforces the distinction without imposing structure.

- Explicit mapping is repetitive where mapping is non-trivial. Mitigation: static mapper methods keep it concise; AutoMapper can be reintroduced later if mapping code genuinely becomes a burden.

## Revisit When

- The project adopts domain events, a transaction pipeline, or another cross-cutting concern that would benefit from a unified dispatch pipeline.

- Read models diverge significantly from write models (denormalized views, cross-aggregate projections) — CQRS becomes worth evaluating for specific views.

- Application is extracted to a separate deployment unit where dispatcher-based command routing becomes relevant.

- Explicit mapping becomes a demonstrated maintenance burden (many DTOs, many fields, repeated patterns).

None are currently active.

## Open Questions

None.

**End of ADR-0004.**
