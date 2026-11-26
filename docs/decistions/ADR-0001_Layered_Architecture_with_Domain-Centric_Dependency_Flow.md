# ADR-0001: Layered Architecture with Domain-Centric Dependency Flow

**Status:** Accepted  
**Date:** 2026-11-09  
**Decision Type:** Architecture  
**Decision Scope:** Dependency direction and layer boundaries only

## 1. Context

The Submittal Tracker's value lies in the correct handling of a business lifecycle — creation, submission, review, revision, and closure of construction submittals. The business concepts (Submittal, Revision, Review, Decision, Acknowledgement) are defined in the Domain Model and carry behavior, invariants, and cross-entity rules.

The three failure modes that motivated this decision are not hypothetical for this project — they are the default outcomes for web applications of this shape:

1.  **Business logic scatters.** In the absence of an explicit structural rule, the Submittal state machine ends up partially implemented in controllers (transition validation), partially in database constraints (status check constraints), and partially in procedural service methods. No single place owns the rule; the state machine becomes unknowable by reading any one file.

2.  **The data model becomes the design.** Entities degrade to anemic property bags. Behavior that belongs on Submittal — SubmitRevision, RecordDecision, Acknowledge — gets pushed into service methods that operate on DTOs, because there is no structural reason for entities to hold behavior.

3.  **Technology leaks into the domain.** EF Core navigation properties, \[Key\] attributes, and serialization concerns become part of the domain types. The domain model can no longer be compiled without infrastructure packages, and its unit tests require a DbContext.

The structural decision that responds to these failure modes is **dependency direction**: which layers may depend on which. That is the scope of this ADR.

The decision below is about dependency direction only. It does not decide decomposition into modules, the location of the DbContext, the shape of Application services, the persistence access pattern, or any other structural choice. Those are owned by separate decisions.

## 2. Decision Scope

| Concern                                                                 | Owner                        |
|-------------------------------------------------------------------------|------------------------------|
| Persistence access pattern (repository vs. direct ORM usage)            | ADR-0003                     |
| Location of the DbContext                                               | ADR-0003                     |
| Shape of Application services (feature-based vs. per-use-case vs. CQRS) | ADR-0004                     |
| Domain/persistence entity unification                                   | ADR-0002                     |
| Authorization model                                                     | ADR-0005                     |
| Composition root mechanics                                              | Presentation Design          |
| Project structure, packages, enforcement tooling                        | Architecture Design Document |

This ADR decides **one thing**: the direction of dependencies between the four layers. Everything else is downstream.

## 3. Decision

The Submittal Tracker uses a **four-layer architecture with inward-pointing dependencies**:

- **Domain** — business concepts: entities, value objects, enumerations, invariants, state machine, domain exceptions.

- **Application** — use-case orchestration, cross-entity rule enforcement, DTOs.

- **Presentation** — HTTP surface, views, composition root.

- **Infrastructure** — technical implementations (persistence, authentication, file storage).

**The rule:** the Domain sits at the center and depends on nothing. Each outer layer depends only on layers further in. No layer depends on an outer layer.

Five specific dependency rules follow:

1.  **Domain depends on nothing.** No references to outer layers, frameworks, or external systems. The business model must be expressible and testable without infrastructure.

2.  **Application depends on Domain.** Orchestration uses business concepts; Application does not depend on Presentation or Infrastructure.

3.  **Presentation and Infrastructure sit outside Application.** Presentation initiates operations; Infrastructure provides technical capabilities. Neither is depended on by Domain or Application at the source-code level. Their concrete implementations are wired at the composition root.

4.  **No circular references.** The dependency graph is a directed acyclic graph.

5.  **Presentation is the sole entry point.** No layer initiates an operation on Presentation.

The concrete project structure, package references per layer, enforcement mechanisms, and composition root are realized in the Architecture Design Document.

## 4. Consequences

### 4.1 Positive

**Domain stability under technical change.** Because Domain depends on nothing, changes to EF Core, [ASP.NET](https://asp.net/) Core, or any persistence or UI technology cannot force a change to the domain model. The domain model is a function of the business rules alone.

**Fast domain tests.** Invariants, value object validation, and state transitions can be tested without a database, HTTP context, or any infrastructure component. A Submittal.RecordDecision test runs in microseconds and cannot fail for infrastructure reasons. For a domain-heavy project with dozens of invariants and a ten-transition state machine, this is the difference between a fast and a slow feedback loop.

**Single point of ownership for business rules.** Entity-owned behavior lives in entities; cross-entity rules live in Application. There is no ambiguity about where a new rule belongs.

**Independent evolution of concerns.** Persistence schema changes touch Infrastructure and the Data Model Document. UI changes touch Presentation. Business rule changes touch Domain. Each concern has an owner.

**Optionality for future surfaces.** If a second delivery surface (API, mobile, background processor) is added, the Application layer is reusable without changes, because it does not depend on Presentation.

### 4.2 Trade-offs Accepted

**Enforcement is convention, not compiler.** The compiler enforces project references, not "no business logic in controllers." Cross-layer violations — a DbContext reference in a controller, a domain entity referencing DateTime.UtcNow — must be caught by code review, or by architecture tests if enforceability is required. This is a real cost, accepted in exchange for the flexibility of convention.

**Navigation overhead.** A developer working on a Submittal feature touches four projects. Understanding "where does this go" requires familiarity with the layering rules. The learning curve is small but real, especially for developers new to the project.

**Ceremony for trivial features.** A one-field status update flows through Presentation → Application → Domain → persistence. For genuinely trivial features, this is more structure than they need. The project accepts this because the features that justify the project are domain-heavy, not trivial.

**Domain purity requires method parameters, not services.** A domain method that needs the current time or a lookup must receive it as a parameter. Submittal.RecordDecision(reviewerUserId, decision, comments, decidedAt) — not Submittal.RecordDecision(reviewerUserId, decision, comments) with an injected IClock. This is deliberate, but requires developers to design domain methods accordingly, and it means the Application layer carries the responsibility of supplying those parameters correctly.

**Ongoing discipline.** The failure modes this ADR responds to are continuously pressure-inviting. "Just this once" shortcuts accumulate. Preventing them is an ongoing organizational responsibility, not a one-time architectural choice.

## 5. Alternatives Considered

Three styles answer the *same question* ADR-0001 answers: **how should dependencies be directed, and what mechanism enforces the direction?** Only these three are considered alternatives here. Styles that answer a different question (horizontal decomposition, persistence access pattern, service shape) are decided elsewhere (see §2 and §7).

### 5.1 Traditional N-Tier Architecture

Organize into vertical tiers — presentation, business, data access — with dependencies typically flowing top-down. Each tier has a distinct technical responsibility, and the business tier hosts business logic.

**Rejected.** N-Tier has layers, but the direction is wrong for protecting the domain. The business tier typically depends on the data access tier, which means business logic couples to the persistence framework. In N-Tier applications of this shape, three outcomes are common:

- Business logic becomes procedural — service classes mutate DTOs, and the domain concepts degrade to anemic data holders.

- Framework concerns flow into the business tier because it depends on the data access tier.

- The state machine scatters across the business tier, database constraints, and controllers — the exact failure mode this ADR responds to.

N-Tier solves a legitimate problem — organizing code by technical responsibility — but it does not structurally protect the domain from the data access tier. The choice between N-Tier and domain-centric layering is not "more structure versus less structure"; it is **which direction the same amount of structure points**.

### 5.2 Unstructured Single-Project Monolith

Place all code in a single project, organized by folder convention.

**Rejected.** The specific protection this ADR exists to guarantee — the domain has no framework dependencies — requires **structural enforcement**, not convention. A single project provides no compiler-level barrier between the domain and frameworks. Three consequences follow:

- Business logic migrates into controllers because there is no structural boundary that requires it to live elsewhere.

- Domain entities acquire framework references incrementally — a \[Key\] attribute here, a using Microsoft.EntityFrameworkCore there — because nothing prevents it.

- The Data Model becomes the Domain Model by default, as entities are shaped by persistence requirements rather than business requirements.

A highly disciplined single-developer team might succeed with a single project. But the guarantee is weaker: a rule that can only be enforced by discipline is not a rule this ADR can rely on. The difference between single-project and domain-centric layering is not aesthetic — it is whether the protection is **structural** or **conventional**.

### 5.3 Alternatives Not Considered Here

The following styles were considered during the architectural decision but belong to different decisions, not to ADR-0001:

| Style                                     | Why not an alternative here                                                                                                                                                                                                                                                                          | Where decided                                                   |
|-------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------|
| Vertical Slice                            | Answers how code is organized horizontally (by feature vs. by layer), not how dependencies are directed. A vertical slice has an inward-dependency implication — dependencies are minimized across slices — but that implication follows from the horizontal organization, not the other way around. | Belongs to the horizontal-decomposition decision, not this one. |
| Clean / Hexagonal / Onion with Repository | Same inward-dependency direction as the chosen style; the difference is whether Application talks to persistence through a repository abstraction. That is a **persistence access** decision, not a **dependency direction** decision.                                                               | ADR-0003                                                        |
| Modular Monolith                          | Orthogonal to dependency direction. Modular monolith addresses horizontal decomposition into capability-aligned modules; layering addresses vertical dependency direction. The two are compatible and can be combined, but neither is an alternative to the other.                                   | Separate decision                                               |

## 6. Reconsideration Criteria

Reevaluate this decision when concrete evidence shows the layering is no longer serving its purpose:

| Trigger                                        | Signal                                                                                                                                                                                                                             |
|------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Boundary discipline repeatedly breaks down** | Three or more code reviews in a quarter fail to prevent business logic in controllers or persistence access in views, without a corrective action being effective                                                                  |
| **Team narrows to one or two developers**      | The coordination benefit of explicit layer boundaries is outweighed by the navigation cost for a small team with stable context                                                                                                    |
| **Domain becomes genuinely anemic**            | Business logic is concentrated in Application by design rather than by accident; if entities are correctly data-holders, the layering is over-structured for this domain                                                           |
| **A second bounded context appears**           | A genuinely separate capability emerges; reassess whether the current layering remains the right structural approach, or whether additional structure beyond layering is needed. That reassessment belongs in a separate decision. |
| **A second delivery surface appears**          | Adding an API, mobile client, or background processor stresses the current Presentation-only entry point                                                                                                                           |

None of these triggers are currently active.

## 7. Related Decisions

| ADR                                                                                      | Relationship                                                                                                                                                         |
|------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **ADR-0002** — Unified Domain and Persistence Model                                      | Depends on Domain being framework-free (established by this ADR); defines how domain entities map to persistence structures without reintroducing framework concerns |
| **ADR-0003** — Repository Pattern and Unit of Work Behind Application-Owned Abstractions | Decides persistence access within the layered structure; uses Application-owned abstractions to preserve the inward dependency rule                                  |
| **ADR-0004** — Feature-Based Application Services                                        | Defines the Application layer's operation shape within the layered structure                                                                                         |
| **ADR-0005** — Business User.Role as the Authoritative Role Source                       | Relies on layering to place authorization in Application and Security, not in Domain                                                                                 |
| **ADR-0011** — Audit Records Created Inside Domain Methods                               | Depends on Domain owning its behavior                                                                                                                                |
| **ADR-0012** — Guid User Identifiers Throughout the Application                          | Ensures identifier consistency across the layer boundary                                                                                                             |

## 8. Summary

The Submittal Tracker uses four layers — Domain, Application, Presentation, Infrastructure — with dependencies pointing inward. Domain holds business concepts and depends on nothing. Each outer layer depends only on layers further in. No circular dependencies.

The decision responds to three concrete failure modes — business logic scattering, anemic domain models, technology leakage — that are the default outcome for web applications of this shape. The layering is the most consequential structural choice for protecting the domain from erosion.

Two styles that answer the same dependency-direction question were evaluated and rejected:

- **N-Tier** — same layering, wrong direction. Business logic couples to data access; the domain degrades to anemic data holders.

- **Single-project monolith** — no structural enforcement. The domain-protection guarantee degrades to developer discipline.

Styles that answer a different question (vertical slice, Clean with repository, modular monolith) were deliberately excluded from Alternatives — they belong to separate decisions with their own ADRs.

The accepted trade-offs — convention-based enforcement, navigation overhead, ceremony for simple features, parameter-passing for domain purity, ongoing discipline — are the cost of protection. They are justified because the project's central value is correct business rule handling.

The concrete realization — project structure, package references, enforcement mechanisms, composition root — is documented in the Architecture Design Document.

**End of ADR-0001.**
