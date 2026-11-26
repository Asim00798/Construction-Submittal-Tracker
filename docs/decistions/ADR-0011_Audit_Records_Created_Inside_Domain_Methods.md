# ADR-0011: Audit Records Created Inside Domain Methods

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Who creates the domain audit records (StatusTransition, ReturnByOverride, ReviewReassignment) and where in the code they are created  
**Related:** ADR-0001, ADR-0002, ADR-0004

**Decision drivers:**

- Audit records are part of the state change they document — the state change and its audit record must be atomic.

- The Domain layer owns the state machine (ADR-0001); the state machine's history belongs with it.

- Application must not need to know the structure of domain audit records to trigger domain operations.

## Context

The Submittal Tracker has three audit tables that preserve the history of state-changing operations:

- StatusTransition — one row per state transition of a Submittal (submitted, assigned, decided, acknowledged, withdrawn, abandoned).

- ReturnByOverride — one row per change to a Revision's Return-By date.

- ReviewReassignment — one row per change to a Review's assigned reviewer.

These are *domain* audit records — not operational logs. They carry business context (from/to state, prior/new reviewer, prior/new Return-By date, actor, timestamp, reason) and are queried by users and reporting to understand how a submittal reached its current state. They are not the structured application logging described in Application Design §4.4.

The question is: **when a state change occurs, who creates the audit record — and in particular, does the audit record creation happen inside the same code path that performs the state change, or in a separate step?**

## Decision

**Audit records are created inside the domain method that performs the state-changing operation.** The entity method that mutates state appends the corresponding audit record to its owned collection as part of the same operation.

Three rules:

1.  **The entity method that changes state creates the audit record.** Submittal.SubmitRevision appends a StatusTransition; Revision.OverrideReturnByDate appends a ReturnByOverride; Review.Reassign appends a ReviewReassignment. The audit record and the state change are produced by the same method invocation.

2.  **Audit records are owned by their parent entity.** A Submittal owns its StatusTransition records; a Revision owns its ReturnByOverride records; a Review owns its ReviewReassignment records. The Application layer does not construct them, add them to any DbSet, or otherwise interact with them.

3.  **Actor, timestamp, and reason are method parameters.** The Application layer supplies these values when invoking the entity method (submittal.RecordDecision(reviewerUserId, decision, comments, decidedAt)). The entity captures them into the audit record. This preserves the domain-purity rule from ADR-0001 (Domain does not inject clocks or current-user services) while ensuring the audit record carries the correct context.

The persistence mechanism — the fact that a Submittal and its StatusTransitions are persisted together via the unit of work — is specified in ADR-0003 and the Infrastructure Design.

**Rejected variants:** Application-layer audit creation (a coordination problem — see Alternatives Considered); EF Core interceptors / SaveChanges override (hides the audit trail in a technical mechanism, invisible to the domain); database triggers (invisible to code, hard to test, cannot carry business context); event sourcing as a replacement (a different persistence model, out of v1 scope).

## Alternatives Considered

**Application-Layer Audit Creation**

The Application service performs the state change, then constructs the audit record and stages it for insertion. Two operations per use case.

**Not chosen.** This is the most plausible alternative and the one that reveals why the current decision matters. Its problems:

- **Coordination risk.** Two writes must be committed atomically — the state change and the audit record. If they are committed as separate SaveChangesAsync calls, the state change is persisted before the audit record; a failure in between leaves an unaudited state change. If they are committed together, the Application layer must be aware of both the domain entity and the audit record as separate objects and must add both to the DbContext in a coordinated way — which requires Application to know the audit record's structure.

- **Structure leakage.** To construct a StatusTransition, Application must know its fields (from-status, to-status, actor, timestamp, reason). It must build the object correctly — the from-status from the current state (which it must have observed before the operation), the to-status from the operation's effect (which the entity method sets internally), the actor from ICurrentUserService, the timestamp from TimeProvider, the reason from the caller. Each field must be populated correctly by Application, and Application's understanding of the state machine must stay in sync with the entity's.

- **Duplication with the domain.** The entity method already knows the from-state (it just validated it) and the to-state (it just set it). Recomputing these in Application duplicates the state machine's logic and introduces a source of drift.

The Application-layer audit approach makes sense when audit records are administrative — for example, a general "who changed what" log across all entities, generated by a cross-cutting concern. It does not make sense when audit records are *business* history — when the state transition is meaningful, its audit is the record of that meaning, and both belong in the same place.

**EF Core Interceptors or SaveChanges Override**

An EF Core interceptor examines changes in SaveChanges and generates audit records automatically for entity types it recognizes.

**Not chosen.** Interceptors are useful for cross-cutting technical concerns — soft-delete flags, CreatedAt/UpdatedAt columns, concurrency token handling. They are not appropriate for *business* audit:

- **Invisible to the domain.** The domain entity method performs a state change; the interceptor observes it after the fact. The domain code has no record of the audit — a developer reading Submittal.SubmitRevision would not see that a StatusTransition is generated.

- **Requires reverse-engineering.** The interceptor must infer what happened from EF Core's change tracking — old value, new value, entity state. It has no access to domain-level intent (what *business operation* caused this change, what *reason* the operator supplied). The audit record would be a technical diff, not a business record.

- **Hard to test.** The audit behavior lives in a framework hook rather than in a testable entity method. Testing "does submitting a revision create a status transition?" would require a database and EF Core's interceptor pipeline, not a direct call to the entity.

- **Fragile under changes.** New audit trails, new reason strings, new contexts for transitions would require changes to the interceptor — a technical component — rather than to the domain entity that carries the business meaning.

Interceptors would be the right choice if audit were purely technical (a diff log). It is not.

**Database Triggers**

A SQL Server trigger on Submittals (or Revisions, or Reviews) creates audit rows when the corresponding table is updated.

**Not chosen.** Triggers have the same invisibility problem as interceptors, with additional costs:

- **Invisible to the domain** and to anyone reading the codebase — the audit behavior is only discoverable by examining the schema.

- **Cannot carry business context.** A trigger sees the old row and the new row. It cannot see the reviewer who recorded the decision, the reason the submitter gave, or the business operation that caused the change. Audit records would be technically complete but business-empty.

- **Cannot be tested via the application's test suite.** Trigger behavior is tested only by querying the database after a full round-trip, and testing requires a SQL Server instance.

- **Difficult to maintain.** Triggers accumulate over time, refer to evolving table schemas, and become a maintenance burden separate from the application's own evolution.

Triggers are appropriate for technical audit trails in systems where the application code cannot be trusted to generate them (e.g., ensuring a "last modified by" column is always populated). They are not appropriate for business audit.

**Event Sourcing as a Replacement**

Replace the current state-plus-audit model with event sourcing, where the state *is* the sequence of events. Query state by replaying events; query audit by reading the event stream.

**Not chosen.** Event sourcing is a different persistence model with its own costs:

- **Application-wide shift.** Event sourcing is not just an audit strategy — it changes how state is persisted, queried, and migrated. It would require rewriting the Domain, Application, and Infrastructure layers to work with events rather than state.

- **Schema evolution burden.** Events are immutable by definition; changing an event's schema requires versioning strategies (upcasting, projections) that are meaningfully more complex than migrating a table.

- **Read model complexity.** Event sourcing typically pairs with CQRS — separate write model (event stream) and read model (projection) — which is a decision this project has not made (ADR-0004).

- **Overkill for the audit requirement.** The audit records here document *state transitions*, not *all events*. A StatusTransition record per state change (which is what the current model provides) is the audit trail the business asked for. Event sourcing would provide a much richer history with much greater complexity, exceeding the requirement.

Event sourcing becomes worth evaluating if the domain grows event-heavy, if temporal queries become a first-class requirement, or if the audit trail needs to capture operations beyond the current three. None of those conditions exist in v1.

**Separate Audit Service**

An IAuditService (or similar) exposed to the Application layer, with methods like RecordStatusTransition(...), called by Application after the entity method returns.

**Not chosen.** This is a variant of the Application-layer audit approach with an additional layer of indirection. Its problems are those of the Application-layer approach (coordination, structure leakage, state-machine duplication) plus an abstraction that does not solve them. The service would need the same parameters, the same knowledge of the state machine, and would still require coordination with the entity change.

The audit service would be justified if audit were a distinct bounded context with its own rules — e.g., if different audit records had different lifecycles, retention policies, or consumers. Within this project, the three audit tables share the same lifecycle (append-only, owned by their parent entity, persisted atomically with the parent). A single service would not simplify anything; it would only add indirection.

## Rationale

The decision follows from the relationship between state changes and their history:

- **A state transition is a business event.** Its audit record is the record of that event, not a technical artifact generated by an observer. The domain code that knows a transition happened is the domain code that should record it.

- **Atomicity is structural.** If the entity method creates both the state change and the audit record, they are persisted together or rolled back together — there is no window in which one exists without the other. The Application layer does not need to coordinate two writes.

- **Context is preserved.** The entity method has the from-state, the to-state, the actor (as a parameter), the timestamp (as a parameter), and the reason (as a parameter). It captures all of them in the audit record. Application supplies them once; they arrive intact.

- **The audit trail is testable.** Testing "does submitting a revision create a status transition with the correct from/to state?" is a direct test of Submittal.SubmitRevision — a pure unit test with no database, no interceptor, no trigger.

- **The domain layer owns its own history.** The Submittal entity carries its StatusTransitions collection. Loading a submittal loads its history. Every revision's outcome is available on the entity, not scattered across a separate service. The Application layer can read the history through the entity or (more commonly) through the query contract, which projects it to a DTO.

The decision has real costs, named precisely in Consequences.

## Consequences

### Positive

- **Atomic state-and-history writes.** The state change and its audit record are one operation on one entity — persisted together or rolled back together. No coordination between Application and Domain is required.

- **Business context preserved.** The audit record carries the from-state, to-state, actor, timestamp, and reason — exactly what the domain method knows at the moment of the transition.

- **Testable in isolation.** A Submittal.RecordDecision test verifies both the state transition and the StatusTransition record without a database or an EF Core pipeline.

- **History is naturally scoped to the entity.** Loading a submittal loads its history. The entity's StatusTransitions collection is the authoritative record; no external service needs to be queried to understand how the submittal reached its state.

- **No reverse-engineering required.** A developer reading Submittal.SubmitRevision sees exactly what the audit record contains, because the code that creates it is right there.

- **Application is unaware of audit structure.** Application invokes submittal.SubmitRevision(byUserId, plannedReturnByDate, submittedAt) and does not need to know that a StatusTransition is created, what its fields are, or how it is persisted.

### Negative

- **Entity methods grow in responsibility.** A state-changing method does more than change state — it also appends the audit record. This is a modest increase in method size, but it is the correct allocation: the entity method is the atomic unit of state change, and its audit is part of that unit.

- **Entity methods receive more parameters.** The actor, timestamp, and reason that would otherwise be inferred or supplied to an audit service must be passed to the entity method directly. This makes the method signature longer (RecordDecision(reviewerUserId, decision, comments, decidedAt)) and requires the Application layer to supply correct values for each. ADR-0001's framework-free Domain rule mandates this parameter-passing.

- **The entity's collection grows.** Submittal.StatusTransitions accumulates one record per state transition over the submittal's lifetime. For a typical submittal, this is 3–6 records; for an unusually revised submittal, perhaps a dozen. Memory cost is negligible; loading cost is linear in transitions. Mitigation: the collection is loaded only when needed (detail views, audit-history queries); list views do not load it.

- **Changing audit behavior requires changing the entity.** If the business later requires a new field on StatusTransition (e.g., a "source operation" identifier), the change touches the entity method, the audit record's attributes, and the entity configuration. This is a feature, not a bug — business audit changes *should* require touching the domain code that produces them.

- **Audit records are visible as part of the entity.** A Submittal that is loaded for a read-only operation may inadvertently load all its audit records if the repository was not designed carefully. Mitigation: repository method documentation states which graph is loaded (Infrastructure Design); list views use query contracts (DTOs, no entity loading).

- **Audit is not enforced at the database level.** Nothing at the database level prevents an audit record from being omitted (if some future code path bypasses the entity method). Mitigation: the entity method is the only public path to change state — the state field is a private setter (Domain Design EC-02), the transition methods are the only way to change it, and each of them appends the audit record. This is a structural guarantee, not just a convention.

## Revisit When

- **Audit requirements expand to technical audit** — e.g., "every field change should be logged" or "every read access should be audited." These are different concerns from business audit and would justify a different mechanism (interceptor, log aggregation).

- **The audit trail must be queried outside the application's own processes** — e.g., by a compliance system, by an external regulator, by a data warehouse that ingests audit records. If so, additional export mechanisms may be needed alongside the current approach.

- **Event sourcing becomes a first-class requirement** — if the domain evolves to event-heavy semantics, temporal queries, or reconstruction-from-events, the current audit model is subsumed by event sourcing. That decision belongs to a future ADR.

- **Application-level audit or general observability requirements diverge from domain audit** — if the two need distinct lifecycles, retention policies, or consumers, they may need to be separated (currently they are already separate: domain audit in the entity; structured logging in Application §4.4).

- **The audit trail's role shifts from "history" to "compliance artifact"** — if a regulator requires specific guarantees (immutable, cryptographically signed, retention-locked), the current append-only approach may need to be strengthened with database permissions, retention locks, or cryptographic mechanisms.

- **A concrete bug is caused by the audit pattern** — e.g., a state change persisted without an audit record, a performance issue from loading large audit collections, or a developer confusion about where audit is generated. The current design is sound but should be evaluated if it fails in practice.

None are currently active.

## Open Questions

None.

**End of ADR-0011.**
