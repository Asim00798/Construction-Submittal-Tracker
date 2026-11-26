# ADR-0002: Unified Domain and Persistence Model

Status: Accepted  
Date: 2026-11-12  
Decision type: Architecture  
Scope: Whether domain entities and persistence entities are the same classes or separate classes  
Decision drivers: 14 entities whose domain shape and table shape do not diverge; a single SQL Server database; a small team; a framework-free Domain (ADR-0001)  
Related: ADR-0001, ADR-0003, ADR-0004

## Context

The Domain Model defines 14 entities and several value objects (SubmittalNumber, SpecSectionCode, FileReference) that must be persisted with EF Core. The question is whether the classes that express the domain are also the classes EF Core materializes, or whether two sets of classes are kept with a mapping layer between them.

This ADR decides only that. The location of the DbContext and the repository pattern are decided in ADR-0003. The ORM is a platform constraint. The mapping configuration for each entity is specified in Infrastructure Design.

## Decision

We will use one class per concept. Domain entities are also the persistence entities, and EF Core maps them to tables through IEntityTypeConfiguration\<T\> classes in Infrastructure, using the Fluent API.

1.  There is no separate persistence class, such as SubmittalRecord, that mirrors a domain entity.

2.  No EF Core attributes (\[Key\], \[Required\], \[Column\], and so on) appear on domain classes. All mapping lives in Infrastructure.

3.  Domain classes may carry the minimum EF Core materialization mechanics: a private parameterless constructor, private setters, and private backing fields for collections. They are not part of the public surface.

4.  Value objects are mapped with HasConversion or OwnsOne, configured in Infrastructure.

## Alternatives Considered

Split model (domain class plus persistence class, with a mapping layer): Not chosen. It is the only option that answers the same question differently. It would roughly double the entity classes and add manual mapping for 14 entities with nested value objects. It would also introduce silent drift, where a field added to one class is dropped by the mapping. For this project the domain and persistence shapes are the same by design, so the split adds cost without benefit.

Attribute-based mapping and configuration placed in the Domain layer are variants of the chosen option. Both would force Domain to reference EF Core, which ADR-0001 forbids.

## Rationale

The domain and persistence shapes do not diverge here, so a second set of classes would only add a mapping step. A single class removes the drift between two classes and leaves one place to read for what an entity is. The cost is that EF Core's requirements shape the class slightly. Keeping all mapping in Infrastructure limits that cost to a few mechanical members.

## Consequences

### Positive

- One class per concept, with no mapping code or mapping tests for entities.

- No drift between a domain class and a persistence class.

- Domain behavior is tested directly on the entity.

### Negative

- The domain is "mostly pure," not identical to what it would be without EF Core. It carries private constructors, private setters, backing fields, the RowVersion property, and internal visibility for Infrastructure. Mitigation: these are documented as persistence concessions and are not part of the public surface.

- An unmapped property is ignored silently. Mitigation: architecture tests and a review of the model snapshot with each migration.

- Value object mappings must be updated whenever the value object changes. Mitigation: configuration lives next to the other mappings and is covered by tests.

- Heavily divergent read shapes are discouraged. Mitigation: query contracts project into DTOs, so reads do not use entities.

## Revisit When

- A second persistence backend is needed (for example a document store or search index as a primary store).

- An entity requires behavior or identity that EF Core cannot express through the unified model.

- Read shapes diverge so far from the entities that projections no longer cover them.

- Persistence mechanics repeatedly leak into business logic, shown by bugs or review findings.

- A requirement demands domain classes with no persistence members at all.

None are currently active.

## Open Questions

None.
