# ADR-0013: Modular Monolith with Namespace-Based Modules

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** How the codebase is decomposed horizontally — into what units, enforced how  
**Related:** ADR-0001, ADR-0003, ADR-0004

**Decision drivers:**

- Deployment must remain a single unit (no microservices operational cost) — see ADR-0009.

- Module boundaries must be enforceable at the code level; otherwise the modules are documentation, not architecture.

- Module organization must match the business model's capability boundaries — Submittals, Projects, Users, SpecSections, Companies.

- Enforcement must not depend on project-per-module overhead at this scale (~15 use cases, one bounded context).

## Context

The layered architecture (ADR-0001) establishes vertical structure — Domain, Application, Presentation, Infrastructure. It does not address how the code within each layer is organized horizontally. Without a horizontal organizing principle, each layer becomes a single undifferentiated mass of classes, and the failure mode that layering is meant to prevent — cross-cutting concerns bleeding across capabilities — reappears in a different form:

- Business logic for submittal submission reaches into project membership checks, user lookups, and spec section reads, without any structural signal that these are capabilities the code is crossing into.

- A change to how project membership is validated ripples through every code path that happens to reference it, because there is nothing distinguishing "code that belongs to Projects" from "code that belongs to Submittals."

- "Where does this new code go?" becomes ad hoc — the folder that happened to hold similar-looking code becomes the default, and the codebase's shape drifts by accident.

The question this ADR answers is: **how is the code decomposed horizontally, and what enforces the decomposition?**

Two orthogonal concerns must both be addressed:

1.  **What units to decompose into** — business capabilities (Project, Submittal, User) or features (a use case and its collaborators)?

2.  **How to enforce the units** — physical separation (one .NET project per module), namespace convention, internal visibility, architecture tests, code review?

## Decision

**The Submittal Tracker is a modular monolith: a single deployable unit organized internally into business-capability modules with explicit public surfaces, enforced by architecture tests and namespace convention.**

Six rules:

1.  **Single deployment.** One process, one database, one deployment. Microservices are not adopted (they would violate ADR-0009's deployment model and introduce operational complexity the project does not need).

2.  **Seven modules, one per business capability plus Common.** Submittals, Projects, Users, SpecSections, Companies, Dashboard, Common. The modules map to the business model's capability boundaries (BM §7, §9). Dashboard is a read-only composition module that owns no domain concepts (Module Design §2.1.1); Common holds shared contracts (DomainException hierarchy, FileReference, PagedResult\<T\>, IUnitOfWork, IFileStorageService) that every other module may depend on.

3.  **Modules are namespace-based within the existing four projects.** One .NET project per layer (Domain, Application, Infrastructure, Web); within each project, one namespace per module (SubmittalTracker.Domain.Submittals, SubmittalTracker.Application.Projects, etc.). Not project-per-module.

4.  **Each module has an explicit public surface.** The module's root namespace contains only its public types. Non-public types live under the module's .Internal sub-namespace. Every module exposes what other modules need; everything else is internal by convention.

5.  **Cross-module communication follows the rules.** Read via the target module's public query contracts; write via the target module's public services; entities are referenced across modules by ID only. The rules are in Module Design §2.4–§2.6 and are not restated here.

6.  **Enforcement is by architecture tests and namespace convention, not by** internal **visibility.** This is the load-bearing point that must be stated honestly: internal is per-assembly, not per-namespace. A type marked internal in Domain is visible to every other namespace in the same Domain assembly — every module. internal prevents cross-assembly access (e.g., the Web project cannot reference an internal Application type), but it does **not** prevent cross-module access within the same assembly. Module boundary enforcement therefore depends on:

    - **Architecture tests** (NetArchTest or ArchUnitNET) that verify specific cross-module rules: no type in Application.Submittals references Application.Projects.Internal.\*; no Domain entity in one module has an object-typed property pointing to a Domain entity from another module; no Application type references an Infrastructure type or EF Core; no circular module dependencies.

    - **Namespace convention** — the .Internal sub-namespace makes non-public types visible in the tree, so code review can catch violations.

    - **Code review discipline** — the conventions cannot be fully automated; some rules (e.g., "minimal public surface") depend on judgment.

**Rejected variants:**

- **Project-per-module (24 projects: 6 modules × 4 layers)** — rejected for the build/navigation overhead that 24 projects impose on a single-developer-or-small-team context without proportionate benefit at ~15 use cases. Discussed further in Alternatives Considered.

- **No modules (single project with folders)** — rejected because folders do not enforce anything. Without architecture tests and a declared public surface, the horizontal decomposition becomes documentation that the code can violate freely.

- **Relying on** internal **visibility for enforcement** — rejected because internal is per-assembly, not per-namespace. internal provides cross-assembly enforcement only; it does not enforce module boundaries within a single layer's assembly. Relying on it would create a false sense of enforcement.

## Alternatives Considered

All alternatives below answer the same horizontal-decomposition question that this ADR answers. Vertical decomposition (layers) is ADR-0001's territory and is not reconsidered here.

**Project-per-Module (24 Projects)**

One .NET project per module per layer: SubmittalTracker.Domain.Submittals, SubmittalTracker.Domain.Projects, ..., SubmittalTracker.Application.Submittals, ..., and so on. Project references enforce module boundaries at the compiler level; internal types are truly internal to their module's assembly.

**Not chosen.** The strongest alternative from a purity standpoint, and the one a reader of this ADR will most often ask about. The reasons for rejecting it:

- **Build overhead.** 24 projects compile sequentially (modulo parallelization within a solution); IDE project load, solution exploration, and NuGet restore all scale with project count. For a small solution, this is a real, ongoing cost — measurable in developer iteration time.

- **Navigation overhead.** A developer working on a Submittals use case touches SubmittalTracker.Domain.Submittals, SubmittalTracker.Application.Submittals, SubmittalTracker.Infrastructure.Submittals, SubmittalTracker.Web.Submittals — four projects — plus the projects of any module it depends on (Users, Projects, SpecSections, Companies for Submittals). The blast radius of exploration is larger than the code justifies.

- **No proportionate benefit.** The benefit is compiler-enforced module boundaries. Architecture tests provide the same enforcement at the module level (a test failure is a build failure, functionally equivalent to a project reference violation), without the 24-project tax. The benefit is real; the cost is not justified.

- **Structural overhead scales with capability count.** Every new module in the future would add four projects. At seven modules, that is 28 projects; at ten modules, 40. Project-per-module is the right choice when the module count is small and stable, or when the module boundaries need hard isolation (e.g., different teams own different modules with separate release cadences). Neither condition is currently true.

Project-per-module becomes worth re-evaluating when the module count is small enough that the 4-per-module cost is negligible, or when the module boundaries need physical separation (e.g., for separate deployment — but that would be a decision toward microservices, not toward more projects within one solution).

**Single Project Without Modules**

Place all code in one .NET project per layer, organized by technical concern or by layer subfolder (Domain/Entities, Application/Services, and so on). No module boundaries.

**Not chosen.** This is the "no horizontal structure" baseline. It provides no mechanism to prevent cross-capability coupling; a Submittal use case can freely reference Project.Archive code without any signal that the code is crossing a boundary. Without modules, the layered structure organizes *by layer* but leaves *within-layer* organization undefined — which is where the horizontal coupling lives.

The single-project structure is legitimate for very small applications where the domain is one capability (e.g., a calculator, a form submission tool). The Submittal Tracker has five distinct business capabilities that warrant explicit boundaries.

**Microservices**

Decompose the system into independently deployable services, one per capability (Submittals service, Projects service, Users service, SpecSections service, Companies service), communicating over HTTP or a message broker.

**Not chosen.** The decision belongs to ADR-0009 (single-tenant deployment) and is reinforced here for completeness:

- **Operational complexity.** Service discovery, inter-service authentication, distributed tracing, network failure handling, per-service deployment pipelines — infrastructure the project does not need at ~15 use cases, one team, one customer.

- **Distributed consistency.** Submittal lifecycle operations span Submittals, Projects, and Users. In a microservice model, this would require sagas or eventual consistency patterns. The current model uses a single database transaction (ADR-0003).

- **Fault isolation is not a driver.** The application serves one customer, one team; a failure of the whole application is a failure of the whole application regardless of how it is decomposed.

Microservices would be justified by independent scaling requirements, independent team ownership of services, or independent deployment cadences — none of which applies here.

**Vertical Slice Architecture**

Organize by feature/use case rather than by business area: one folder per use case containing its request, handler, validation, persistence logic, and any DTOs it needs. Cross-feature dependencies are minimized by convention.

**Not chosen.** Vertical slice and modular monolith are both answers to "how to decompose horizontally," but they decompose on different axes: vertical slice by *feature* (a use case); modular monolith by *business area* (a capability containing many use cases). Both are legitimate; the choice depends on which axis better matches the domain's natural seams.

In this project, the natural seams are business areas, not features, because:

- **The Submittal entity graph is shared across many use cases.** Submission, review assignment, decision recording, acknowledgement, revision, withdrawal, and abandonment all operate on the same Submittal aggregate. A vertical slice for "submit revision" would still need to know about the Submittal's structure — and so would every other Submittal-related slice. The slices would either duplicate the Submittal logic (creating drift) or converge on a shared kernel that is functionally the Submittals module.

- **The domain model is cohesive by capability.** The 14 entities cluster naturally into five capability groups (Submittals, Projects, Users, SpecSections, Companies). Slicing by feature would cut across these clusters.

- **Cross-capability use cases exist.** "Create a submittal" touches Projects (project membership), Users (responsible reviewer), SpecSections (which section applies), and Submittals (the submittal itself). In a vertical slice model, this use case spans four capability groups — it is not a clean feature slice.

Vertical slice would be the stronger choice if the domain had weak cross-feature cohesion (e.g., a suite of independent tools) or if the application were genuinely feature-orthogonal. This domain is neither.

## Rationale

The decision reflects four judgments:

**1. Single deployment is not negotiable for v1.** ADR-0009 establishes single-tenant deployment. Whether the internal code is modularized is independent of that deployment choice — but the deployment choice rules out the microservices alternative as a horizontal decomposition strategy.

**2. Horizontal decomposition matters even in a monolith.** Without modules, the layered structure alone does not prevent cross-capability coupling. The business model has five distinct capabilities; the code should reflect them. This is where modules earn their place: they turn "we have capabilities" into "the code is organized by capability, and cross-capability access is explicit and controlled."

**3. Namespace-based is the right form at this scale.** The alternative — project-per-module — is *more* enforced but at a cost (24 projects, navigation overhead, iteration time) that is not justified at 14 entities, ~15 use cases, and a small team. Namespace-based modules with architecture tests provide the same conceptual structure and the same enforcement of specific rules, at a fraction of the structural overhead.

**4. Enforcement must be honest about what** internal **does.** The rule that most commonly goes unstated in modular monolith ADRs is that internal is per-assembly, not per-namespace. Claiming internal enforces module boundaries in a namespace-based model would be incorrect and would create a false sense of security. The correct position — architecture tests are the enforcement, internal and namespace conventions are the discoverability layer — must be stated explicitly, because the failure mode (a developer believing internal provides protection that it does not) is silent.

## Consequences

### Positive

- **Single deployment, single build.** No CI/CD multiplication, no cross-project coordination, no distributed deployment concerns. The build stays under a minute at this code size.

- **Module boundaries visible in code.** A developer navigating the solution sees Application.Submittals, Application.Projects — the business model's capabilities are legible in the namespace tree.

- **Cross-capability coupling is explicit.** When Submittals reaches into Projects, the reference is to Application.Projects.IProjectQueryService, not to a random service class. The direction of the dependency is stated, reviewable, and testable.

- **Architecture tests provide compiler-level enforcement of the rules that matter.** A test that fails when Application.Submittals references Application.Projects.Internal.\* provides the same protection a project reference would, at the cost of a test rather than a project.

- **Cheap to add a module.** A new business capability adds a namespace per layer, not four new projects. The structural cost of capability growth is low.

- **Cheap to promote a module to a project.** If a module's boundary needs to become a compiler-enforced project boundary later (for organizational reasons, extraction to a service, or a business-critical isolation requirement), the code is already organized by the module's namespace. Promotion is a .csproj extraction, not a re-architecture.

### Negative

- **Enforcement depends on tests, not the compiler.** A module boundary violation compiles successfully; it fails an architecture test. If the architecture test is not written for a specific rule, or is not run in CI, the rule is unenforced. Mitigation: the architecture test suite is part of the build, and the rules that matter (cross-module internal access, entity object references across modules, Application → Infrastructure) have explicit tests.

- internal **does not mean "internal to the module."** It means "internal to the assembly." A developer reading a type marked internal might assume it is protected from other modules when it is not. Mitigation: the .Internal sub-namespace signals the convention; code review reinforces it; architecture tests enforce it. The convention and the enforcement together make the intent clear even though the C# keyword alone does not.

- **Violations are discovered at test time, not compile time.** A developer adding a cross-module reference to an internal type succeeds at compile time and fails when the architecture test runs — which may be seconds or minutes later. Mitigation: the test suite runs locally as part of the standard development workflow; the failure message names the rule violated (see Module Design §2.9 for the naming convention).

- **Namespace discipline requires ongoing attention.** A new type added in Application.Submittals.Persistence is implicitly public unless marked otherwise. The convention is that anything not part of the module's public surface lives under .Internal. Mitigation: code review; architecture tests that assert the intended structure (e.g., "no type outside Domain.Submittals references Domain.Submittals.Internal.\*").

- **The public surface is a convention, not a hard boundary.** A module can accidentally expose a public type that should be internal. The compiler does not prevent this. Mitigation: code review of the module's root namespace contents; the module's public surface is small and stable enough that drift is detectable.

- **Cross-module read composition happens at Application.** Dashboard, for example, depends on Submittals and Projects query contracts, not on their entities. This is a deliberate boundary but means that adding a new read that composes across many modules requires explicit contract additions. Mitigation: this is exactly what the modules are designed to control — cross-module reads are reviewed, not accidental.

## Revisit When

- **The module count grows substantially.** If the application grows to 15+ modules, the namespace-based approach (with its test-based enforcement) becomes harder to keep disciplined. Project-per-module becomes worth the 4-per-module cost as the module count grows.

- **A module needs to be extracted to a separate deployment.** If one capability (e.g., a future Reporting module) needs independent deployment — different scaling, different release cadence, different operational profile — extraction to a microservice is a natural next step. The namespace-based organization makes extraction mechanical: the module's namespaces become a project, the project becomes a service, the cross-module contracts become the service's API.

- **A second team takes ownership of a subset of modules.** Namespace-based modules do not provide hard isolation between teams; the code in Application.Submittals and Application.Projects sits in the same assembly, and the compiler does not prevent one team's code from referencing the other team's types. If team boundaries become organizational constraints, project-per-module provides the physical separation teams often want.

- **Architecture test enforcement proves insufficient in practice.** If cross-module violations consistently pass review and are discovered only after they are costly to unwind, the enforcement is too weak. Project-per-module provides compiler-level enforcement.

- **The application is prepared for a multi-tenant SaaS offering** (ADR-0009 revisit). Multi-tenancy often intersects with module boundaries — a shared tenancy layer, tenant-scoped queries across modules, or extraction of specific modules to independent scaling. The module structure and the deployment structure would need to be reevaluated together.

- **The domain model consolidates or splits capability boundaries.** If the business model's capability boundaries change (e.g., two capabilities merge, one capability splits into two), the module structure should follow. This is a normal evolution, not a crisis — it is the reason the modules are business-aligned rather than technically-aligned.

None are currently active.

## Open Questions

None.

**End of ADR-0013.**
