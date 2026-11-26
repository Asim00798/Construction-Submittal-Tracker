# Construction Submittal Tracker
## Domain Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Domain Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Initial Specification |
| **Aligned With** | Domain Model v1.1, Architecture Design v2.1, Data Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 2 of 7 |

---

## 4. Domain Layer Design

### 4.1 Entity Design Conventions

| # | Convention |
|:---:|---|
| EC-01 | Every entity has a `Guid` identity property, set at construction and immutable after creation. |
| EC-02 | Property setters for business state are `private` or `internal`. Only entity methods can mutate state. |
| EC-03 | Entity construction goes through a static factory method (`Create(...)`) or a constructor that enforces invariants and returns a fully-valid instance. No partially-initialized entities. |
| EC-04 | Entities have parameterless constructors only when needed for persistence materialization; these constructors are `private` and only accessible to the persistence layer via reflection-free EF Core mechanisms. |
| EC-05 | Every entity-owned operation validates its preconditions and throws a domain exception on failure. No operation leaves the entity in an invalid state on exception. |
| EC-06 | Every state-changing operation that requires an audit trail creates its audit record atomically as part of the same operation. |
| EC-07 | Entities do not depend on the persistence layer, HTTP, logging, or time services. Where such a value is needed, it is passed as a method parameter. |
| EC-08 | Entities encapsulate behavior, not just state. An entity with only properties and no methods is a design smell and must be justified. |
| EC-09 | Entities reference other entities within the same module by object navigation (e.g., `Revision.Review`). They reference entities from other modules by identifier only (see §4.11). |

### 4.2 Entity Identity and Equality

| # | Convention |
|:---:|---|
| ID-01 | Identity is the `Guid` primary key. Two entity instances are equal if and only if they are of the same type and have the same identity value. |
| ID-02 | Equality is implemented via a base class or interface that compares identity values. Transient entities (not yet persisted) compare equal only to themselves. |
| ID-03 | Entities override `Equals` and `GetHashCode` to reflect identity equality. |
| ID-04 | Entity identity is set at construction and never modified. |

### 4.3 Collection Encapsulation

| # | Convention |
|:---:|---|
| CC-01 | One-to-many collections are exposed as `IReadOnlyCollection<T>` or `IReadOnlyList<T>`. The underlying collection is a private field (`List<T>` or similar). |
| CC-02 | Addition and removal to a collection go through entity methods (`AddRevision`, `RemoveMember`), not via direct mutation of the collection. |
| CC-03 | Collection methods enforce any invariants related to the collection (e.g., "at least one revision" for `Submittal`, "one review per revision" for `Revision`). |
| CC-04 | Collections returned from entity methods are the underlying collection cast to the read-only interface — not a copy. Copying is expensive and unnecessary; the read-only interface prevents mutation. |
| CC-05 | EF Core materialization of collections uses a documented mechanism (private backing field access) that preserves encapsulation. |

### 4.4 Value Object Design Conventions

| # | Convention |
|:---:|---|
| VO-01 | Value objects are immutable — either `record` types or `sealed` class with `private readonly` fields. |
| VO-02 | Value objects validate in the constructor and throw `ValueObjectValidationException` on failure. |
| VO-03 | Value objects define equality by their constituent values, not by reference. |
| VO-04 | Value objects provide a canonical `ToString()` representing their value (used for display and logging). |
| VO-05 | Value objects do not depend on external services, persistence, or time. |
| VO-06 | Value objects may contain other value objects (e.g., `SubmittalNumber` contains `SpecSectionCode` and `Sequence`). |

### 4.5 Enumeration Design Conventions

| # | Convention |
|:---:|---|
| EN-01 | Enumerations are C# `enum` types, not classes. This is a deliberate simplification — enumerations in this system are small, stable, and value-only. |
| EN-02 | Each enumeration value has a corresponding database string representation (mapped in Infrastructure, see §8.4). |
| EN-03 | Enumerations that appear in business rules (e.g., `SubmittalStatus`, `ReviewDecision`) are validated in Domain. Invalid values (impossible via enum, but relevant for parsing) throw a domain exception. |
| EN-04 | Enumerations do not contain business methods. Behavior associated with an enumeration value lives in the entity that uses it. |
| EN-05 | A `null` value for a non-nullable enumeration is treated as a defect. Where optional states exist (e.g., a Decision that has not yet been made), the field type is `ReviewDecision?` (nullable) and `null` is a meaningful state. |

### 4.6 Domain Exception Hierarchy

The domain exception hierarchy:

```text
DomainException (abstract base, in Common)
├── InvariantViolationException
├── InvalidStateTransitionException
├── PreconditionFailedException
└── ValueObjectValidationException
```

| Exception | Raised when |
|---|---|
| `InvariantViolationException` | An `INV-xxx` rule from the Domain Model is violated by an entity operation |
| `InvalidStateTransitionException` | An operation attempts a state transition not permitted by the state machine |
| `PreconditionFailedException` | An operation is invoked in a state or context where it cannot be applied (`PRE-xxx` from Domain Model) |
| `ValueObjectValidationException` | A value object constructor receives invalid input |

**Conventions:**

| # | Convention |
|:---:|---|
| DE-01 | All domain exceptions extend `DomainException` from the Common module. |
| DE-02 | Domain exceptions are never caught inside Domain. They propagate to the Application layer. |
| DE-03 | Domain exceptions carry a stable message (may be displayed to users) and an optional structured context (entity type, entity identifier, rule identifier). |
| DE-04 | Domain exceptions do not include stack traces or internal state in their user-visible messages. |

### 4.7 Invariant Enforcement Patterns

| # | Convention |
|:---:|---|
| IE-01 | Entity invariants (`INV-xxx`) are enforced inside entity methods, before any state mutation. If the invariant cannot be preserved, the method throws before making changes. |
| IE-02 | Invariants that span multiple properties are checked together in the method that would violate them. |
| IE-03 | Value object invariants are enforced in the constructor; invalid value objects cannot be constructed. |
| IE-04 | The entity's factory method is the only way to construct a valid new entity. Preconditions for construction (e.g., "a `Submittal` must have a `Project`") are enforced in the factory. |
| IE-05 | Nullable reference types are used throughout. A non-nullable reference on an entity means the invariant "this must never be null" is enforced. |

### 4.8 State Transition Implementation Pattern

State transitions follow a uniform pattern:

1. **Public entity method** — named after the business operation (e.g., `SubmitRevision`, `RecordDecision`, `Acknowledge`).
2. **Precondition check** — validate that the entity is in the correct state, invariants are preserved, and required inputs are valid.
3. **State mutation** — update entity properties, append audit records (e.g., `StatusTransition`), and update the entity's status field.
4. **Exception on failure** — throw `InvalidStateTransitionException` if preconditions fail; throw `InvariantViolationException` if an invariant would be violated.

**Conventions:**

| # | Convention |
|:---:|---|
| ST-01 | Status is represented by an enumeration (`SubmittalStatus`). The status field is a `private set` property on the entity. |
| ST-02 | Each permitted transition has a dedicated method on the entity. There is no `SetStatus(SubmittalStatus)` public method. |
| ST-03 | Transition methods append a `StatusTransition` record to the entity's owned collection as part of the same operation. |
| ST-04 | Transition methods set `ClosedAt` (or other terminal-state markers) when the transition reaches a terminal state. |
| ST-05 | Transition methods that require an actor identifier (for audit) accept it as a method parameter, not as entity state. |
| ST-06 | Transition methods that require a timestamp accept it as a method parameter (or via a parameter supplied by the Application layer that received it from the time abstraction). |
| ST-07 | Terminal states (`Approved`, `Closed`, `Rejected`, `Withdrawn`, `Abandoned`) have no outgoing transition methods. Attempting to invoke a transition method on a terminal entity throws `InvalidStateTransitionException`. |

### 4.9 Audit Record Creation Pattern

| # | Convention |
|:---:|---|
| AR-01 | Audit records are created inside the entity method that triggers the audit event. The Application layer never constructs audit records directly. |
| AR-02 | Audit records are entities themselves (e.g., `StatusTransition`, `ReturnByOverride`, `ReviewReassignment`), owned by their parent entity. |
| AR-03 | Audit records carry the actor identifier, timestamp, and business-relevant context (from/to state, reason where required). |
| AR-04 | Audit records are append-only. The entity never exposes a mutation method for an audit record. |
| AR-05 | Audit records are exposed via `IReadOnlyCollection<T>` from the parent entity. |
| AR-06 | Audit record types are internal to their module — exposed to other modules only as DTOs via the module's read contract. |

### 4.10 Domain Scope

#### 4.10.1 Included

- **Entities** — business concepts with identity and behavior.
- **Value Objects** — immutable, value-defined concepts.
- **Enumerations** — finite sets of values.
- **Invariants** — entity-level rules enforced inside entity methods.
- **State machine** — transitions implemented as entity methods.
- **Domain exceptions** — the domain's error vocabulary.

#### 4.10.2 Excluded

| Excluded concept | Rationale |
|---|---|
| Domain Services | No behavior in this domain requires coordination between multiple entities that cannot be handled by a single entity or an Application service. Cross-entity rules belong to the Application layer per the Architecture Design. |
| Domain Events | No asynchronous side effects within the domain are required. All side effects are handled synchronously by the Application layer via the module's public contracts. |
| Specifications | No complex query composition objects. Queries live in query contracts (§5.3). |
| Aggregates / Aggregate Roots | The Domain Model explicitly excludes DDD aggregates. Entity graphs are managed by the Application layer through repository contracts. |
| Repositories in Domain | Repository contracts are owned by Application, not Domain. |
| Factories (as separate classes) | Entity construction is via static factory methods on the entity itself. No separate factory classes. |
| Domain Events, Integration Events | Not modeled. Cross-module communication is synchronous via service and read/write contracts. |

### 4.11 Cross-Module Domain References

Domain entities in one module may need to relate to concepts owned by another module (e.g., a `Submittal` in the Submittals module belongs to a `Project` in the Projects module). The following rules govern how those cross-module references are expressed.

> **The rule:** a domain entity references an entity from another module by identifier only. It never holds an object-typed navigation property to another module's entity.

| # | Convention |
|:---:|---|
| XMR-01 | Cross-module entity references use identifier properties (e.g., `Submittal.ProjectId : Guid`, `Submittal.ResponsibleCompanyId : Guid`, `Submittal.SpecSectionId : Guid`). |
| XMR-02 | Cross-module entity references never use navigation properties (e.g., there is no `Submittal.Project : Project` property). |
| XMR-03 | Cross-module value objects may be shared when they represent a genuinely shared concept (e.g., `SpecSectionCode` is used by both Projects and Submittals). Value objects are owned by one module and consumed by others through its public surface. |
| XMR-04 | Cross-module entities are never shared as properties, method parameters, or return types. Only their identifiers cross module boundaries. |
| XMR-05 | Domain exceptions may cross module boundaries via the Common module's exception hierarchy. |

**Rationale:**

| Concern | How the ID-only rule addresses it |
|---|---|
| **Module independence** | Object references across modules would create implicit coupling: loading a `Submittal` would pull in the `Project` graph, or worse, navigation access (`submittal.Project.Name`) would let domain code reach into another module's internals. ID references keep the modules independent — each module owns its own entities and graph. |
| **Aggregate boundary clarity** | Although the domain does not use DDD aggregates, ID-only references make the "owning" module of each concept explicit. The Projects module owns `Project`; Submittals only knows `ProjectId`. |
| **Loading behavior** | Loading an entity graph includes owned children (e.g., `Submittal.Revisions`) but never another module's entities. Cross-module data is fetched explicitly at the Application layer via the other module's query contract. |
| **Persistence simplicity** | Foreign keys map directly to the identifier properties. There is no cross-module `Include` chain — EF Core cannot accidentally load another module's graph. |
| **Testability** | A module's entities can be tested with identifier values alone — no need to construct entities from other modules. |

**Pattern for accessing cross-module data:**

When a domain operation requires data from another module (e.g., validating that a project is active before allowing a submittal to be submitted), the check is performed at the Application layer by loading the cross-module data through the other module's query contract, then passing any needed scalar values into the domain method as parameters. The domain entity never holds a reference to another module's entity, and the domain method never calls another module's service.

**Enforcement:**

| # | Convention |
|:---:|---|
| XMR-E01 | Architecture tests verify that no domain entity in module X has a property, parameter, or return type that is a domain entity from module Y (excluding the Common module and shared value objects). |
| XMR-E02 | Code review verifies that cross-module data is fetched at the Application layer via query contracts, not navigated via entity properties. |

---

*End of Domain Design.*
