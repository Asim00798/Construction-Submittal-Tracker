# ADR-0014: Shared Database with Cross-Module Foreign Keys

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Whether the modules share one database schema or have separate schemas/databases, and how cross-module data relationships are enforced  
**Related:** ADR-0002, ADR-0003, ADR-0009, ADR-0013

**Decision drivers:**

- Cross-module state changes must be atomic within a single transaction.

- The domain has genuine referential relationships across module boundaries (a Submittal belongs to a Project, references a SpecSection, has a ResponsibleCompany), and those relationships must be enforced at the database level.

- The deployment is single-instance, single-database (ADR-0009); distributed data has no operational consumer.

- The modular monolith's code-level module boundaries (ADR-0013) must not be undermined by data-level choices — but data-level coupling is a separate concern that the code-level boundaries do not remove.

## Context

ADR-0013 establishes that the codebase is organized into modules with enforced boundaries. That decision governs how code references code. It does not govern how data references data.

The business model contains genuine cross-module relationships:

- Submittal (Submittals module) references a Project (Projects module) via ProjectId.

- Submittal (Submittals module) references a SpecSection (SpecSections module) via SpecSectionId.

- Submittal (Submittals module) references a ResponsibleCompany (Companies module) via ResponsibleCompanyId.

- ProjectMembership (Projects module) references a User (Users module) via UserId.

- Review (Submittals module) references a User (Users module) via ReviewerUserId.

- Every audit record references a User via the actor field.

Each of these relationships must be persisted. Two dimensions determine how:

- **Storage location** — one database schema shared by all modules, one schema per module within a shared database, or one database per module.

- **Integrity enforcement** — real foreign key constraints, application-level consistency checks, or none.

The question this ADR answers: **which combination does the Submittal Tracker use, and what does that combination cost?**

## Decision

**The Submittal Tracker uses a single shared database schema. All modules' tables live in one schema, and cross-module relationships are enforced by real foreign key constraints.**

Four rules:

1.  **One schema.** Every table from every module lives in one SQL Server schema (dbo or a similarly named schema). There is no schema-per-module separation, no database-per-module separation.

2.  **Real foreign key constraints across module boundaries.** Submittals.ProjectId has a real FK constraint to Projects.ProjectId. Reviews.ReviewerUserId has a real FK constraint to Users.UserId. The constraint is declared, not implied. Referential integrity is enforced by SQL Server, not by application code.

3.  **Cross-module writes participate in one transaction.** A use case that mutates entities across modules (e.g., creating a Submittal and updating the Project's counter, or adding a ProjectMembership while writing a Review) writes to multiple tables in the same schema within the same transaction, using the unit of work (ADR-0003) and the shared DbContext scope.

4.  **Code-level module boundaries are not relaxed.** Even though the physical schema is shared, code does not join across modules outside of the application layer's explicit cross-module contracts (ADR-0013, Module Design §2.4–§2.6). Query contracts do not join to other modules' tables; cross-module reads go through the target module's query contract. The database permits cross-module joins; the code rules forbid them.

The concrete schema, constraints, and indexes are specified in the Data Model Document and Infrastructure Design.

**Rejected variants:** schema-per-module (see Alternatives Considered); database-per-module (distributed transactions and eventual consistency — see Alternatives Considered); no foreign keys, application-level integrity only (see Alternatives Considered); cross-module joins allowed (breaks the module boundary at the code level — not a storage decision but a coupled concern).

## Alternatives Considered

All alternatives answer the same question: how to store and enforce cross-module relationships.

**Schema-Per-Module (One Database, One Schema per Module)**

Each module's tables live in its own schema (submittals.\*, projects.\*, users.\*, etc.). Cross-schema foreign keys are supported by SQL Server.

**Not chosen.** The strongest alternative from a boundary-clarity standpoint. Its advantages are real:

- **Schema ownership is visible.** A developer examining the database sees submittals.Revisions and projects.Projects — the schema names state which module owns which tables.

- **Schema evolution per module.** A module's tables can evolve independently within its schema, reducing the coordination surface for migrations.

- **Extraction is easier.** Extracting a module to a separate service later is a schema-detach operation, not a table-extract-then-reconcile operation.

The reasons for rejecting it at this stage:

- **Cross-schema foreign keys still couple modules.** A submittals.Submittals.ProjectId FK to projects.Projects.ProjectId is still a foreign key. The schema separation provides cosmetic separation, not referential decoupling. The database still enforces the cross-module relationship, and the migration ordering still couples the modules (a migration to users.Users may break submittals.Reviews).

- **Operational complexity without a consumer.** Schema qualification enters every query (SELECT ... FROM submittals.Submittals), every migration, every backup procedure. This is a real ongoing cost that must be paid on every schema interaction. For the benefit of "module ownership is more visible," the cost is not justified at this scale.

- **No extraction benefit until extraction is planned.** Schema-per-module prepares for extraction, but extraction is not planned. Preparing for a future decision that has not been made is speculative architecture (the same reasoning that rejected multi-tenancy in ADR-0009 and external integrations in ADR-0010).

Schema-per-module becomes worth re-evaluating when:

- **Extraction to a service becomes a genuine, near-term plan.** At that point, schema separation is a stepping stone; preparing the schema now for an extraction that may or may not happen is premature.

- **Modules need independent backup/restore.** A specific module's data has retention or compliance requirements that differ from the rest.

- **The team grows large enough to want schema-level ownership.** Multiple teams, each responsible for its own module's schema, find schema qualification a useful enforcement of ownership.

None of these conditions apply in v1.

**Database-Per-Module**

Each module has its own database. Cross-module relationships are enforced by application code (an ID reference is checked against the other module's database via an API call or a cross-database query).

**Not chosen.** This is the "pre-microservices" data topology: modules are physically isolated at the data layer, but the code runs as one process. Its characteristics:

- **No cross-database foreign keys.** Cross-module integrity is application-enforced, which is exactly the burden that a shared database removes.

- **No cross-database transactions.** A use case that must change data in two modules would require a saga, a two-phase commit, or eventual consistency.

- **Operational multiplication.** N modules means N databases means N backup/restore procedures, N migrations, N connection strings.

This is the data topology that a microservices deployment naturally takes (ADR-0009's microservices alternative). Adopting it inside a monolith introduces the costs of microservices without the deployment flexibility.

**No Foreign Keys — Application-Level Integrity Only**

Store IDs as plain columns without foreign key constraints. Verify referential integrity in Application code before inserts and updates.

**Not chosen.** This is the "loosen the coupling" alternative: the database no longer enforces cross-module relationships, only code does. Its characteristics:

- **Guarantees degrade to conventions.** A FK is a database-level guarantee: no row can violate it. An application check is a code-level guarantee: no row violates it *if the check is called on every write path*, *if the check is called in the right order*, *if the check is inside the same transaction*, and *if nobody bypasses the code*. Each of these is a "if" that can silently fail.

- **Orphan rows become possible.** With no FK, a Submittal.ProjectId pointing to a deleted Project is not prevented by the database. Application code must handle the "project deleted under me" case that the FK would have made impossible.

- **Recovery and reconciliation costs.** Without FKs, audits of orphan rows are periodic operational tasks: query for Submittals whose ProjectId doesn't exist; query for Reviews whose ReviewerUserId doesn't exist. These are exactly the queries that FKs make unnecessary.

- **The coupling is still there — only its enforcement changes.** A Submittal still references a Project; removing the FK does not remove the relationship. It only removes the database's ability to enforce it, pushing enforcement into code that must be written, reviewed, and tested.

The "no FKs" approach is legitimate in systems where:

- FKs would be too expensive at the write rate (very high-throughput systems).

- The schema is genuinely aggregated across independently-evolving services (microservices with per-service databases).

- Deletion is soft and referential integrity is not a first-class concern.

None of these apply. The write rate is modest, the modules are in one process, and referential integrity is a primary concern for an audit-heavy domain.

**Cross-Module Joins Allowed in Application Code**

Shared schema, real FKs (as chosen) — but allow Application services to join across modules' tables when querying.

**Not chosen.** This is not a storage decision; it is a code-boundary decision that would violate ADR-0013. It is named here because the shared schema makes cross-module joins *possible* at the SQL level, and without an explicit rule they become *accidental* at the code level:

- A SubmittalsService query that joins Submittals to Projects to fetch the project's name in one round trip is more efficient than calling IProjectQueryService.GetByIdAsync for each submittal.

- A Review query that joins Reviews to Users to fetch reviewer display names is faster than the two-step approach.

The code rules (ADR-0013, Module Design §2.4–§2.6) forbid these joins: cross-module reads go through query contracts. Query contracts do not join to other modules' tables. The database permits it; the code is disciplined not to.

The discipline is what preserves the modular structure despite the shared schema. If cross-module joins were allowed, the schema would become the actual coupling surface, and the code-level modules would be a fiction.

## Rationale

The decision reflects four judgments:

**1. Cross-module state changes must be atomic.** The Submittal creation use case writes a Submittal, its initial Revision, and updates Submittals.CurrentRevisionId — a single transaction with real consistency requirements. If the write to Submittals succeeds and the write to Revisions fails, the submittal has no revision, which violates an invariant. A shared database with a single DbContext (ADR-0003) makes this atomicity structural. Schema-per-module preserves it via cross-schema transactions; database-per-module loses it (distributed transactions).

**2. Referential integrity is a first-class concern.** The audit-heavy domain means orphan rows are unacceptable — a StatusTransition whose actor no longer exists cannot be interpreted; a Review whose reviewer has been deleted (rather than deactivated) cannot be read. Real foreign keys prevent this at the database level, which is the strongest guarantee available.

**3. The modular monolith's code boundaries are the modularity; the shared schema is the deployment reality.** The modules organize code. The shared schema does not undermine that organization — it accepts that data-level coupling is part of any single-database architecture. The choice is not "should data be coupled?" (it is) but "how should that coupling be enforced?" Real FKs enforce it at the strongest level available.

**4. Cross-module joins must be explicitly forbidden, not accidentally allowed.** The shared schema makes cross-module joins *possible*. The code rules forbid them. This is where the honest cost of the shared schema lives: the code discipline is not structural, it is enforced by architecture tests and review. The modularity is preserved by the code, not by the database.

The trade-off this ADR accepts is stated plainly in Consequences: **modules are decoupled at the code level but coupled at the data level.** This is the modular monolith's central cost, and it is named explicitly so that future maintainers understand what the modularity does and does not guarantee.

## Consequences

### Positive

- **Database-enforced referential integrity across module boundaries.** Orphan rows are structurally impossible. Every cross-module ID points to a real row, or the transaction fails.

- **Atomic multi-module writes.** A use case that spans modules (Submittal creation reading Projects, SpecSections, Companies; member addition writing to ProjectMemberships) executes in a single transaction with ACID guarantees.

- **Single backup, single restore, single connection string.** Operational simplicity is preserved. There is no coordination between multiple database backups.

- **Migrations are sequential and coherent.** One migration sequence for one database means the schema is always in a consistent state; there is no risk of "module A is migrated but module B is not."

- **Cross-module queries are possible (but disciplined).** When a cross-module join is genuinely necessary (dashboard aggregations), the database permits it. The code rules forbid it in general but acknowledge it as available for specific cases.

- **The code-level module boundaries remain the primary organizing principle.** A developer navigates the code by module, not by schema. The database's physical structure is a deployment concern, not a design concern.

### Negative

- **Modules are coupled at the database level.** Schema changes to Users affect every module with a FK to it. Schema changes to Projects affect every module that references Projects.ProjectId. The coupling is invisible at the code level but real at the schema level.

- **Cross-module joins are possible in code and must be prevented by discipline.** A query in SubmittalsService can join Submittals to Projects without any database-level restriction. Preventing this requires architecture tests and code review, not structural enforcement. A shortcut in one query creates a code-level coupling that the module boundaries were designed to prevent.

- **Extraction to a service requires breaking FKs.** If a module is later extracted to a microservice (ADR-0013 revisit), the FKs from that module's tables to other modules' tables must be replaced with application-level integrity checks. This is real work — the FK constraints and the cross-module joins they enable must be removed carefully.

- **Migrations are not module-independent.** A migration to Users runs even if no Users feature has changed; a migration to Submittals runs even if no Submittals feature has changed. In practice, migrations are infrequent, and a shared migration sequence is simpler than coordinating per-module migrations.

- **The database becomes a shared ownership surface.** Any module's team can (in principle) change any table's schema. Ownership is by convention: a Users table's schema is owned by the Users module's team, not by the team that happens to change it. Without schema-per-module, this ownership is invisible at the database level.

- **Single database is a single scaling unit.** If one module's data grows much faster than others (e.g., StatusTransitions grows to millions of rows while Projects stays small), the whole database scales as a unit. There is no "scale Submittals independently" story. For this application's write rate and data volume, this is not a concern; for a system with heterogeneous growth rates across modules, database-per-module would offer independent scaling.

## Revisit When

- **A module needs independent deployment.** Extracting a module to a service (per ADR-0013's Revisit When) requires reevaluating the shared schema. The FKs must be broken; the cross-module reads must go through APIs; the cross-module writes must use sagas or eventual consistency.

- **Modules need independent backup or retention.** If a specific module's data has different backup/restore cadence, different retention (e.g., audit records with 7-year retention, operational data with 1-year retention), or different compliance requirements, schema separation or database separation becomes a genuine need.

- **One module's data volume grows to dominate the database.** If StatusTransitions reaches billions of rows and dominates backup time, table partitioning (within the shared schema) is a first-tier mitigation; database-per-module for that specific module would be a second-tier consideration.

- **Cross-module joins prove un-preventable.** If architecture tests and code review consistently fail to prevent cross-module joins in code, the code-level modularity is being undermined by the shared schema's affordance. At that point, either the module boundaries are not being honored in practice (a code problem), or the shared schema is an architectural mistake (a storage problem). The distinction matters; the ADR would be reevaluated only if the latter is demonstrated.

- **A second database technology is introduced for a specific concern.** If the application grows a search capability backed by a specialized store (e.g., Elasticsearch for full-text search over documents), or a cache layer (e.g., Redis for session or projection caching), the schema's "single database" premise becomes "primary database plus auxiliary stores." That is not a change to this decision for the primary data — but it is a decision in its own right about how auxiliary stores relate to the primary.

- **The tenant model changes** (per ADR-0009 revisit). Multi-tenancy would require deciding whether tenancy is achieved via shared schema with TenantId, schema-per-tenant, or database-per-tenant — each of which is a data-level decision that supersedes this one.

None are currently active.

## Open Questions

None.

**End of ADR-0014.**
