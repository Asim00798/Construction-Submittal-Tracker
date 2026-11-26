# Construction Submittal Tracker
## Technical Design Overview

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Overview (README) |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.6 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Data Model v1.1, Domain Model v1.1, TRD v1.3 |
| **Platform** | ASP.NET Core MVC (.NET 8 LTS), SQL Server |
| **Position in Document Set** | Document 1 of 8 — the map |

---

## 1. What Is Technical Design?

Technical Design is the bridge between architecture and implementation. It answers how the code is written in each part of the system.

The Architecture Design Document decides the shape of the system — layers, modules, dependency direction, persistence approach, deployment model. The Technical Design takes those decisions as given and specifies the concrete contracts, conventions, patterns, and structures that developers follow when writing code.

The distinction in one line:

- **Architecture** — what the system is.
- **Technical Design** — how to write it.
- **Implementation** — writing it.

The Technical Design sits between architecture and code. It does not reopen architectural decisions; it does not prescribe line-by-line implementation. It defines the shapes and contracts that every implementation will conform to, so that many developers can build consistently against one design.

---

## 2. The Document Set

The Technical Design is split into eight documents. Each has a single purpose and is versioned independently.

| # | Document | Covers |
|:---:|---|---|
| 1 | Technical Design Overview (this document) | The map, the organizing dimensions, namespace conventions, module list, upstream references |
| 2 | Module Design | Module inventory, ownership, public surfaces, encapsulation rules, cross-module dependency and communication rules, dependency matrix, enforcement mechanisms |
| 3 | Domain Design | Entity, value object, enumeration, exception, invariant, and state machine conventions |
| 4 | Application Design | Persistence contracts, service patterns, cross-module communication, cross-cutting application designs (validation, exception taxonomy, logging), reminder queries |
| 5 | Infrastructure Design | Persistence implementations, database implementation, data access patterns, composition root, health checks, solution and build configuration |
| 6 | Presentation Design | Controller, view model, Razor, anti-forgery, error page, client-side patterns |
| 7 | Security Design | Authentication, identity management, authorization, secrets handling, HTTPS/transport |
| 8 | File Storage Design | File storage contract, implementation, upload/download flows, partial-failure handling, alternative implementations |

### 2.1 Current Versions

| Document | Version |
|---|:---:|
| Technical Design Overview | 1.6 |
| Module Design | 1.0 |
| Domain Design | 1.0 |
| Application Design | 1.0 |
| Infrastructure Design | 1.0 |
| Presentation Design | 1.0 |
| Security Design | 1.0 |
| File Storage Design | 1.0 |

### 2.2 Future Additions

Additional capability documents may be added when a capability's scope grows enough to warrant its own document (e.g., splitting File Storage into Local and Cloud, or Security into Authentication and Authorization). Each split is additive; the eight documents above remain.

---

## 3. How the Documents Fit Together

### 3.1 Two Dimensions

The technical design is organized along two dimensions. Each document belongs to one.

| Dimension | Answers | Documents |
|---|---|---|
| **Layer** | How is code written in this structural tier? | Module Design, Domain Design, Application Design, Infrastructure Design, Presentation Design |
| **Capability** | How is this cross-cutting concern implemented end-to-end across layers? | Security Design, File Storage Design |

- **Layer documents** describe *forms* — patterns for writing code in each tier.
- **Capability documents** describe *slices* — end-to-end designs for a cross-cutting concern.

The same code can be described by both dimensions without overlap: a layer document says how the code is shaped; a capability document says how the concern works end-to-end.

### 3.2 Cross-References

Companion documents reference each other's content using the pattern "see [Document Name] §X.Y.Z." Content is referenced, never duplicated.

### 3.3 Peer Precedence

When two documents address the same topic, the document that owns the topic governs; the other references it rather than restating it.

---

## 4. Reference Data

### 4.1 Namespace Conventions

Namespace roots follow the pattern `SubmittalTracker.<Layer>.<Module>`:

| Layer | Root namespace | Module example |
|---|---|---|
| Domain | `SubmittalTracker.Domain` | `SubmittalTracker.Domain.Submittals` |
| Application | `SubmittalTracker.Application` | `SubmittalTracker.Application.Submittals` |
| Infrastructure | `SubmittalTracker.Infrastructure` | `SubmittalTracker.Infrastructure.Submittals` |
| Web | `SubmittalTracker.Web` | `SubmittalTracker.Web.Controllers.Submittals` |

### 4.2 Modules

The application has seven modules: six business modules plus Common.

| Module | Owns these concepts |
|---|---|
| **Submittals** | Submittal, Revision, SubmittalDocument, Review, ReviewReassignment, Acknowledgement, ReturnByOverride, StatusTransition, SubmittalNumber, SubmittalType, SubmittalStatus, ReviewDecision, FileReference |
| **Projects** | Project, ProjectSpecSection, ProjectMembership, ProjectStatus |
| **Users** | User, UserRole, UserStatus |
| **SpecSections** | SpecSection, SpecSectionCode, EntityLifecycleStatus |
| **Companies** | ResponsibleCompany, CompanyType |
| **Dashboard** | *(no own domain concepts — composes reads from other modules)* |
| **Common** | DomainException hierarchy, IFileStorageService contract |

Ownership and encapsulation rules for modules are defined in Module Design.

### 4.3 Solution Structure

Four projects, one per layer:

```text
SubmittalTracker.sln
├── SubmittalTracker.Web              (Presentation)
├── SubmittalTracker.Application      (Application)
├── SubmittalTracker.Domain           (Domain)
└── SubmittalTracker.Infrastructure   (Infrastructure)
```

Project references, package inventory, target framework, and build configuration are specified in Infrastructure Design.

### 4.4 Upstream Documents

| Document | Role |
|---|---|
| Architecture Design v2.1 | Structural decisions the technical design formalizes |
| Domain Model v1.1 | Business concepts and invariants |
| Data Model v1.1 | Persistence structure |
| Requirements Document v1.3 | Functional and non-functional requirements |
| ADRs *(when authored)* | Rationale for architectural decisions |

> **Precedence rule:** Where any document in the technical design set contradicts an upstream document, the upstream document wins.

---

## 5. Where to Start

- **New to the project?** Read this Overview, then the Architecture Design v2.1, then the Domain Model v1.1.
- **Designing or adding modules?** Read Module Design.
- **Writing domain code?** Read Domain Design.
- **Writing application services?** Read Application Design (and Domain Design as context).
- **Writing persistence code?** Read Infrastructure Design.
- **Writing controllers or views?** Read Presentation Design.
- **Working on authentication or authorization?** Read Security Design.
- **Working on file uploads or downloads?** Read File Storage Design.

---

*End of Technical Design Overview.*
