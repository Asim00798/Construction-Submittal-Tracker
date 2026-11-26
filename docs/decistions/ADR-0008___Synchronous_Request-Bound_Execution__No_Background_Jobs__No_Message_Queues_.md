# ADR-0008: Synchronous Request-Bound Execution (No Background Jobs, No Message Queues)

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Where all work runs — within the HTTP request or outside it — and what mechanisms are available for deferred or scheduled execution  
**Related:** ADR-0010 (no external integrations), ADR-0004 (feature-based services)

**Decision drivers:**

- The application has no work that cannot complete within an HTTP request's time budget.

- The v1 scope excludes features that traditionally require background processing (email delivery, external sync, long-running reports).

- Operational simplicity is a first-order concern; message queues, schedulers, and workers add infrastructure that must be deployed, monitored, and kept alive.

- Reminders are a query surface, not a delivery mechanism — they are views over existing data, not work to be scheduled.

## Context

Web applications commonly defer work outside the HTTP request for reasons such as:

- **Long-running operations** (report generation, batch processing, file transcoding) that would exceed the client's patience or the server's request-time limits.

- **Scheduled tasks** (nightly cleanup, daily digests, periodic reconciliations) that must run on a cadence.

- **Asynchronous side effects** (sending email, publishing to a message queue, notifying third-party systems) whose latency and failure must not affect the user's request.

- **Event-driven coordination** (integration between bounded contexts or with external systems).

The question this ADR answers is: **does the Submittal Tracker need any of these mechanisms in v1, and if so, which?**

## Decision

**All work in the Submittal Tracker runs synchronously within the HTTP request that triggers it.** The application has no background jobs, no scheduled tasks, no message queues, no outbox pattern, and no asynchronous command processing.

Four rules:

1.  **Every use case completes before the HTTP response is returned.** The work performed by an Application service method (load, verify, mutate, persist, log) executes within the request's scope. There is no code path that schedules work to run later.

2.  **Reminders are a query surface, not a delivery mechanism.** "Overdue reviews" and "awaiting acknowledgement" are computed on request by querying the current state of the database; they are not scheduled jobs that push notifications. The user sees reminders when they open their dashboard, not when a background process detects them.

3.  **No scheduling infrastructure exists.** No IHostedService, no BackgroundService, no Hangfire, no Quartz, no message broker. The application is a single process whose only outbound interaction is the database.

4.  **Side effects are limited to what the request can complete.** Audit records, state transitions, and other persistent changes are written before the response is returned. There is nothing to "fire and forget" because there are no side effects whose completion is not the request's concern.

This ADR does not prohibit adding background processing when a future feature requires it. It establishes that v1 has none and that any such addition is a future decision, not an implicit capability.

**Rejected variants:** background job framework in v1 (no jobs to run); message queue in v1 (no inter-service communication, no external integrations); transactional outbox in v1 (nothing to publish asynchronously); asynchronous command handlers (all use cases are quick enough to complete in-request); scheduled reminder delivery (reminders are queried, not pushed, per rule 2).

## Alternatives Considered

**Background Job Framework (Hangfire, Quartz, .NET BackgroundService)**

Introduce a scheduling framework so that future work can be deferred without architectural change.

**Not chosen.** Introducing a background-job framework in v1 without any jobs to run it would add infrastructure (a persistent job store, a processor, a monitoring surface, an operational runbook) with no users. It is the "build it and they will come" failure mode: the capability would either go unused (dead weight) or invite premature use (work deferred outside the request without justification). The correct shape is to add background processing when a specific feature requires it — at which point the framework choice can be made with concrete constraints. Deferring the decision preserves optionality without paying for infrastructure that has no current consumer.

**Message Queue / Event Bus (RabbitMQ, Azure Service Bus, Kafka)**

Introduce a message broker so that state changes can be published and consumed asynchronously.

**Not chosen.** A message queue's value comes from decoupling producers from consumers — useful when consumers are separate processes, run on separate cadences, or need resilience against producer failure. In this deployment, there are no separate consumers: the application is a single process, and every state change is complete when the request ends. Introducing a broker to publish events that have no consumers would be pure overhead. See ADR-0010 for the related decision that rules out external integrations in v1 — the same reasoning applies here: without external systems to integrate with, there is nothing to communicate asynchronously.

**Transactional Outbox**

Persist events to an outbox table in the same transaction as the domain change, and publish them to a message broker from a background processor.

**Not chosen.** The outbox pattern exists to solve the dual-write problem — how to update a database and publish to a broker atomically. Without a broker (see above), there is no second write to make atomic. The outbox's persistence and processing overhead would add complexity to every transactional use case for no benefit.

**Asynchronous Command Handlers**

Application services return immediately, handing off work to a background processor; the HTTP response indicates "accepted" rather than "completed."

**Not chosen.** Two problems:

- **Every use case completes in tens of milliseconds.** Submittal submission, decision recording, acknowledgement — all are a handful of database operations within a single transaction. There is no work to offload. Deferring them to a background processor would make the HTTP request complete before the actual work does — forcing the user to reload to see the result, or requiring polling, or requiring a notification system that doesn't exist.

- **The use cases are transactional.** A submit operation must complete as a single atomic unit; the user must see either "submitted" or "failed" with a reason. An asynchronous handoff would make this distinction impossible to represent to the user without additional machinery (background job tracking, polling, eventual consistency).

**Scheduled Reminder Delivery**

Compute overdue reviews and awaiting acknowledgements on a schedule and deliver notifications (email, dashboard badge, push).

**Not chosen.** Two reasons:

- **No delivery channel exists in v1.** Email is excluded by ADR-0010. Push notifications require a client capable of receiving them; the application is server-rendered MVC. Dashboard badges are already possible without scheduling — a badge is a CSS class applied by the current dashboard query result, not a scheduled event.

- **The business model records reminders as a capability, not a mechanism.** The business expects users to see reminders as they use the application, not to be interrupted by them outside it. Query-based reminders satisfy that expectation directly. When delivery becomes a requirement (see Revisit When), the scheduling infrastructure and the delivery channel become part of the same decision.

## Rationale

The project's scope (submittal management for a single tenant, with no external integrations) does not generate work that requires asynchronous processing. Every use case is a bounded database operation that completes in milliseconds. The reminders the business expects are views over current state, not events to be pushed. The audit trail is written transactionally with the state change that triggers it, not published to a broker for eventual handling.

The absence of external integrations (ADR-0010) compounds this: without external systems to notify, synchronize with, or publish to, there is no producer-consumer boundary that would justify a queue or a scheduler. Adding infrastructure for hypothetical work is exactly the speculative-extensibility trap that architectural discipline is meant to avoid.

The trade-offs of synchronous execution are real but bounded:

- **Request latency includes all work.** For this application, "all work" is a handful of database operations. The cost is negligible.

- **No fault-tolerant retry for deferred side effects.** There are no deferred side effects to retry.

- **No independent scaling of work.** The application scales as a unit; the work does not have a component that would benefit from independent scaling.

- **No persistence of failed work.** A failed request is reported to the user, who retries. There is no queue of failed jobs to manage.

Each of these becomes a genuine cost only if the application grows features that the v1 scope excludes. The Revisit When section identifies the triggers for that evaluation.

## Consequences

### Positive

- The deployment is a single application process with a single outbound dependency (the database). No scheduler, no message broker, no worker, no job store.

- Operational complexity is minimal — one deployment unit to monitor, one process to keep alive, one connection to maintain.

- Failures are visible to the user immediately, in the request that triggered them.

- Use cases are transactional and atomic; there is no eventual-consistency gap to reason about.

- Reminders are queryable through existing infrastructure — no new query surface, no new subscription mechanism.

- Testing is straightforward — every use case runs synchronously and can be asserted against synchronously.

### Negative

- Every request's latency includes all of its work; there is no mechanism to offload slow operations. Mitigation: no operation is slow at this scale; if a future operation is slow, it can be evaluated on its own merits.

- Adding features that require delivery (email, push) or external sync will require introducing background processing at that time. Mitigation: that introduction is a planned, deliberate decision (a future ADR), not an architectural surprise.

- The dashboard reminders are computed on every dashboard load. Mitigation: the queries are indexed and return bounded result sets (top 20 per category); the cost is well within the request budget.

- Any request that exceeds client tolerance (proxy timeout, user impatience) fails visibly rather than being deferred. Mitigation: no current use case approaches that limit.

## Revisit When

- **Email or push delivery becomes a requirement.** Sending email is an outbound operation with its own retry and failure characteristics — the classic justification for a background job or queue. At that point, the mechanism (direct SMTP send from request, background job, or queue-based dispatcher) becomes a decision in its own right.

- **External integrations are introduced.** ADR-0010 excludes them in v1; when that decision is revisited, the integration mechanism (webhook, polling job, queue consumer) will imply a background-processing model.

- **A use case emerges that genuinely exceeds request tolerance** — report generation over a large dataset, batch import, on-demand file conversion, scheduled reconciliation.

- **Reminders need to be pushed to users rather than queried by them** — e.g., a "you have 3 overdue reviews" email the user receives without opening the application.

- **Dashboard reminder queries become a measured performance problem.** If dashboard load time degrades because reminders require expensive aggregations, precomputing reminders via a background job becomes a justified optimization.

- **The application is deployed to multiple instances.** At that point, the question is not just "should work be background" but "how is work coordinated across instances" — a related but distinct decision.

None are currently active.

## Open Questions

None.

**End of ADR-0008.**
