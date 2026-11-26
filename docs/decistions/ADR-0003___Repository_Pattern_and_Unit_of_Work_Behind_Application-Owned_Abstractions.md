# ADR-0003: Application-Owned Persistence Contracts (Repository, Query, and Unit of Work)

Status: Accepted  
Date: 2026-11-12  
Decision type: Architecture  
Scope: How the Application layer accesses persistence, and where the DbContext lives  
Related: ADR-0001, ADR-0002, ADR-0004, ADR-0012

Decision drivers:  
• Application must not reference persistence types. This driver is set by this ADR and extends ADR-0001.  
• Module boundaries must apply to data access.  
• Transaction scope must be expressible in Application.

## Context

Application services must load and save the domain model. ADR-0001 keeps Domain free of frameworks and makes Application depend only on Domain. This ADR extends that rule to Application: its services should not be shaped by EF Core types such as DbContext, DbSet, IQueryable, or Include.

The question is whether Application uses EF Core directly or accesses persistence through contracts it owns. Contract operations are specified in Application Design, and implementations in Infrastructure Design.

## Decision

We will define persistence contracts in Application and implement them in Infrastructure. The DbContext lives in Infrastructure.

1.  Repository interfaces are module-scoped (for example ISubmittalRepository). They load and store entity graphs for write use cases, and expose named operations only.

2.  Query interfaces (for example ISubmittalQueryService) serve reads and return DTOs, never entities. Repositories do not expose queries, and no contract exposes IQueryable.

3.  IUnitOfWork commits changes and runs operations in a transaction. Repositories never save on their own. If a use case spans several repositories, a failure in a later step must roll back earlier changes.

4.  Application has no reference to EF Core or SQL Server packages.

Rejected variants: a generic IRepository\<T\>, because real use cases need named, domain-specific queries and a generic interface cuts across module boundaries; IQueryable\<T\> on contracts, because it leaks EF Core translation rules into Application and moves query optimization to the caller; and repositories that save internally, because a use case spanning several repositories would leave earlier changes committed if a later step fails.

## Alternatives Considered

Direct DbContext in Application: Not chosen. It is the strongest alternative and is reasonable for small projects. DbContext already acts as a unit of work and DbSet as a repository, so the contracts add indirection. We accept that cost because direct use puts EF Core types, tracking behavior, and exception types into every service, which breaks the rule above. Testability is a secondary benefit: services can be tested against fakes, though EF Core with SQLite could also be used.

Repository interfaces in Domain: Not chosen. Persistence is not a business concept. Placing the contracts in Domain would make Domain define what storage operations exist and tie domain changes to persistence changes.

## Rationale

The goal is to keep persistence types out of Application, and the contracts are the minimum structure that achieves it. Module-scoped repositories also apply the module boundary rules to data access. Named operations keep every query visible and let Infrastructure choose how to load each graph.

## Consequences

### Positive
• Application code contains no persistence types.  
• Application services can be tested without a database.  
• Transaction scope is explicit in Application.  
• Data access follows module boundaries.

### Negative
• An extra layer wraps EF Core calls. Accepted as the cost of the rule.  
• Every query shape must be a named method, so new filters mean extending an interface. Mitigation: filter objects with optional properties.  
• Repositories must be designed per use case to avoid loading too much. Mitigation: each method documents the graph it loads.  
• Infrastructure needs integration tests against a real database. Mitigation: run them against SQL Server LocalDB or a container.  
• Contracts partly mirror EF Core's surface, which can feel like ceremony in simple cases.

## Revisit When

• New use cases routinely require new contract methods that only one service uses.  
• Query contracts grow so large that a controlled mechanism, such as specifications, would be simpler.  
• A second persistence store is introduced.  
• Application tests stop using the fakes, so the testability benefit is no longer realized.

None are currently active.

## Open Questions

None.
