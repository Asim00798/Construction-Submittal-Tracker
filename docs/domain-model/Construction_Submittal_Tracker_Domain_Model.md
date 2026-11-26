# Construction Submittal Tracker
## Domain Model Document

| Document Information | Details |
|---|---|
| **Document Type** | Domain Model |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.2 |
| **Status** | Initial Specification |
| **Aligned With** | Technical Requirements Document v1.3, ADR-0001, ADR-0003, ADR-0011, ADR-0017 |

---

## Table of Contents

1. Document Overview
   - 1.1 Purpose
   - 1.2 Scope
   - 1.3 References
2. Domain Model Overview
   - 2.1 Domain Model Description
   - 2.2 Modeling Approach and Notation
   - 2.3 Domain Model Diagram
3. Domain Concepts
   - 3.1 Core Domain Concepts
   - 3.2 Supporting Domain Concepts
   - 3.3 Domain Terminology
4. Domain Entities and Value Objects
   - 4.1 Entity Definitions
   - 4.2 Entity Attributes and Behaviors
   - 4.3 Value Object Definitions
   - 4.4 Domain Enumerations
5. Domain Relationships
   - 5.1 Entity Relationships
   - 5.2 Relationship Cardinality
   - 5.3 Relationship Constraints
6. Domain Rules and Behaviors
   - 6.1 Business Rules
   - 6.2 Domain Invariants
   - 6.3 Domain Operations and Preconditions
   - 6.4 State Transitions and Lifecycle Rules
7. Conclusion

---

## 1. Document Overview

### 1.1 Purpose

This document defines the domain model of the Construction Submittal Tracker. It formalizes the requirements specified in the Technical Requirements Document v1.3 into a structured representation of entities, value objects, enumerations, relationships, rules, behaviors, and lifecycles.

It serves as the reference for:

- **Development** — source of truth for entity design and rule enforcement.
- **Data Modeling** — input to the Data Model Document.
- **Quality Assurance** — specification against which tests are written.

### 1.2 Scope

**In scope:**

- Domain entities, value objects, enumerations, and their relationships.
- Domain rules, invariants, and cross-entity constraints.
- Domain operations, preconditions, and outcomes.
- Domain state transitions and lifecycle.

**Out of scope:**

- Database schema, tables, columns, indexes → Data Model Document.
- Application architecture, layers, dependencies → Architecture Design Document.
- Technical decisions and rationale → ADRs.
- UI, API, and implementation specifics → Technical Design Document.
- Testing strategy → Test Strategy Document.

### 1.3 References

| Reference | Purpose |
|---|---|
| Technical Requirements Document v1.3 | The upstream source. This Domain Model formalizes the functional requirements and honors the technical constraints specified in the Requirements Document. |
| ADR-0001 — Layered Architecture with Domain-Centric Dependency Flow | Establishes the framework-free domain constraint and inward-dependency direction. |
| ADR-0003 — Application-Owned Persistence Contracts | Establishes that repository and query contracts are owned by the Application layer, not the Domain layer. |
| ADR-0011 — Audit Records Inside Domain Methods | Establishes that audit records (`StatusTransition`, `ReturnByOverride`, `ReviewReassignment`) are created inside the entity method that triggers the state change, not by the Application layer. |
| ADR-0017 — Large Aggregate Organization: Partial Classes by Concern, No Behavior Extraction | Establishes the aggregate-root discipline this model applies (§2.2) and the file-organization pattern used for large aggregates. |

Where this document appears to contradict the Technical Requirements Document v1.3, the Requirements Document wins.

---

## 2. Domain Model Overview

### 2.1 Domain Model Description

The Submittal Tracker domain models the process by which the tenant organization's staff manage construction submittals — technical documents submitted for review that must be approved, rejected, closed, withdrawn, or abandoned according to a defined lifecycle.

The domain comprises:

- **Projects** — the construction projects in which submittals occur.
- **Reference data** — specification sections, responsible companies, and users.
- **Submittals** — the central aggregate, owning revisions, reviews, acknowledgements, and audit records.
- **Audit records** — `StatusTransition`s, `ReturnByOverride`s, and `ReviewReassignment`s that preserve history.

The domain is intentionally narrow: it manages submittals and their lifecycle. It does not model scheduling, financials, procurement, or other construction management areas.

### 2.2 Modeling Approach and Notation

This is a rich domain model. Entities encapsulate behavior via named methods that enforce their own rules. External code does not set properties directly.

**What this model uses:**

- **Entities** — objects with identity and lifecycle, holding both state and behavior (rich domain model).
- **Value objects** — immutable objects defined by their values (`SubmittalNumber`, `SpecSectionCode`, `FileReference`, `Email`, `CompanyContact`).
- **Enumerations** — finite value sets (`SubmittalStatus`, `ReviewDecision`, `UserRole`, `SubmittalType`, `CompanyType`, `ProjectStatus`, `UserStatus`, `CompanyStatus`, `SpecSectionStatus`).
- **Relationships** — parent-child ownership within an aggregate, and cross-aggregate references by identifier.
- **Aggregate-root discipline** — `Submittal` and `Project` are aggregate roots. Each owns its child entities (revisions, reviews, acknowledgements, audit records; memberships, spec-section selections), is the only entry point for mutations to its graph, and is the unit of transactional consistency. Cross-aggregate references are by identity only. See ADR-0017.
- **Domain exceptions** — the domain's error vocabulary (see Domain Design §4.6).

**What this model does not use:**

- **No domain events or event publishing** — no asynchronous side effects within the domain; all effects are synchronous within the operation.
- **No named domain services** — no behavior requires coordination between aggregates that cannot live in the aggregate itself. Cross-aggregate rules are enforced by the Application layer within a transaction.
- **No specifications** — no composition objects over queries. Queries live in Application-layer query contracts.
- **No bounded contexts** — the application is a single bounded context. Modules are structural decomposition, not bounded contexts (see Module Design §2).
- **No event sourcing, sagas, or CQRS** — state is persisted directly; no event log as source of truth; no distributed transactions.
- **No factories as separate classes** — construction goes through static `Create` methods on the aggregate root.
- **No repositories defined in the Domain layer** — repository contracts are owned by the Application layer (ADR-0003).

**Notation conventions:**

| Prefix | Meaning |
|---|---|
| `PascalCase` | Entities and value objects |
| `SubmittalStatus.Draft` | Enumeration value notation |
| `INV-` | Entity-level invariants |
| `CROSS-` | Cross-aggregate business rules (enforced by the Application layer) |
| `RULE-` | Additional business rules (audit and history) |
| `PRE-` | Operation preconditions |

### 2.3 Domain Model Diagram

**Legend:**

- `*--` = owned parent-child within an aggregate (child loaded and mutated via parent; the parent is the only entry point — see §5.1)
- `--` = cross-aggregate reference by ID (no navigation property; see §5.3)

---

## 3. Domain Concepts

### 3.1 Core Domain Concepts

The concepts that are the reason the domain exists.

| Concept | Description |
|---|---|
| **Submittal** | The technical submission requiring review. Central aggregate root of the domain. |
| **Revision** | A version of a submittal's documentation. Numbered 1, 2, 3, .... |
| **Review** | The evaluation of one specific revision by a designated reviewer. |
| **Decision** | The reviewer's outcome: Approved, Approved as Noted, Revise and Resubmit, Rejected. |
| **Acknowledgement** | The submitter's recorded confirmation of an Approved as Noted decision, required before closure. |

### 3.2 Supporting Domain Concepts

Concepts that support the core domain.

| Concept | Description |
|---|---|
| **Project** | The construction project in which submittals occur. Aggregate root for the project's memberships and spec-section selections. |
| **Spec Section** | A CSI specification code defining the technical discipline of a submittal. |
| **Responsible Company** | The organization whose work or product a submittal concerns. |
| **User** | A tenant staff member with one of four roles. |
| **Project Membership** | The association of a user to a project. |
| **Project Spec Section** | The association of a spec section to a project. |
| **Submittal Document** | A file uploaded and associated with a specific revision. |
| **Return-By Date** | The deadline for a reviewer to decide a revision. |
| **Return-By Override** | A recorded change to a revision's Return-By date. |
| **Review Reassignment** | An audit record capturing a change of reviewer on a review. |
| **Status Transition** | An audit record of a submittal's status change. |

### 3.3 Domain Terminology

| Term | Definition |
|---|---|
| **Submittal Number** | Human-readable identifier in format `<SpecSectionCode>-<sequence>` (e.g., `03 30 00-001`), unique per project, immutable across revisions. |
| **Current Revision** | The highest-numbered revision of a submittal. Determines the submittal's current status. |
| **Terminal Status** | A submittal status from which no further transitions occur: Approved, Closed, Rejected, Withdrawn, Abandoned. |
| **Ball in Court** | Which role currently owes the next action, derived from status. |
| **Overdue** | Condition where a revision is submitted or under review and the current date is past its Return-By date. |
| **Aggregate** | The unit of transactional consistency and mutation scope. A parent entity plus the child entities it owns. The parent (aggregate root) is the only entry point for mutations to the graph. See §2.2 and ADR-0017. |
| **Tenant** | The single organization operating an installation. All users are its staff. |

---

## 4. Domain Entities and Value Objects

### 4.1 Entity Definitions

| Entity | Category | Identity | Responsibilities |
|---|---|---|---|
| **E1** Project | Supporting (aggregate root) | `ProjectId : Guid` | Maintain project metadata; track selected spec sections and members; prevent new submittals when archived. |
| **E2** ProjectSpecSection | Supporting (owned by Project) | Composite `(ProjectId, SpecSectionId)` | Record which spec sections a project has selected. |
| **E3** ProjectMembership | Supporting (owned by Project) | Composite `(ProjectId, UserId)` | Record which users can act on a project. |
| **E4** SpecSection | Supporting | `SpecSectionId : Guid` | Provide canonical list of spec sections; track active/archived state; enforce unique codes per tenant. |
| **E5** ResponsibleCompany | Supporting | `CompanyId : Guid` | Maintain company metadata; track active/archived state. |
| **E6** User | Supporting | `UserId : Guid` | Represent a business user; track role and active/deactivated state. |
| **E7** Submittal | Core (aggregate root) | `SubmittalId : Guid` | Maintain metadata; own revisions, reviews, acknowledgements, audit records; enforce lifecycle; coordinate operations. |
| **E8** Revision | Core (owned by Submittal) | `RevisionId : Guid` | Track submission date, Return-By date; own documents, review, acknowledgement, overrides. |
| **E9** SubmittalDocument | Core (owned by Revision) | `DocumentId : Guid` | Preserve document metadata per revision. Immutable after creation. |
| **E10** Review | Core (owned by Revision) | `ReviewId : Guid` | Track assigned reviewer; record decision and comments; support reassignment before decision; own reassignment audit records. |
| **E11** Acknowledgement | Core (owned by Revision) | `AcknowledgementId : Guid` | Record who acknowledged and when. Immutable after creation. |
| **E12** ReturnByOverride | Supporting (owned by Revision) | `OverrideId : Guid` | Preserve prior/new Return-By values, reason, actor, timestamp. |
| **E13** StatusTransition | Supporting (owned by Submittal) | `TransitionId : Guid` | Preserve from/to status, actor, timestamp, reason for audit. |
| **E14** ReviewReassignment | Supporting (owned by Review) | `ReassignmentId : Guid` | Preserve prior/new reviewer, actor, timestamp, and reason for each reviewer reassignment. Immutable after creation. |

### 4.2 Entity Attributes and Behaviors

#### E1 — Project

| Attribute | Type | Notes |
|---|---|---|
| ProjectId | Guid | Immutable |
| Number | string | Required, unique per tenant, 1–50 chars |
| Name | string | Required, 1–200 chars |
| DefaultReviewPeriodDays | int | ≥ 1 |
| Status | ProjectStatus | Starts as Active |
| CreatedAt | DateTimeOffset | Set at creation |
| CreatedByUserId | Guid | Set at creation |

**Behaviors:** `Archive()`, `Reactivate()`, `ChangeDefaultReviewPeriod(newDays)`, `SelectSpecSection(specSectionId, byUserId, at)`, `DeselectSpecSection(specSectionId)`, `AddMember(userId, byUserId, at)`, `RemoveMember(userId)`

#### E2 — ProjectSpecSection

| Attribute | Type | Notes |
|---|---|---|
| ProjectId | Guid | Set at selection |
| SpecSectionId | Guid | Set at selection |
| SelectedAt | DateTimeOffset | Set at selection |
| SelectedByUserId | Guid | Set at selection |

**Behaviors:** None — created or removed, never edited.

#### E3 — ProjectMembership

| Attribute | Type | Notes |
|---|---|---|
| ProjectId | Guid | Set at addition |
| UserId | Guid | Set at addition |
| AddedAt | DateTimeOffset | Set at addition |
| AddedByUserId | Guid | Set at addition |

**Behaviors:** None — created or removed, never edited.

#### E4 — SpecSection

| Attribute | Type | Notes |
|---|---|---|
| SpecSectionId | Guid | Immutable |
| Code | SpecSectionCode | Required, unique per tenant |
| Title | string | Required, 1–200 chars |
| Status | SpecSectionStatus | Starts as Active |
| CreatedAt | DateTimeOffset | Set at creation |

**Behaviors:** `Archive()`, `Reactivate()`, `Rename(newTitle)`

#### E5 — ResponsibleCompany

| Attribute | Type | Notes |
|---|---|---|
| CompanyId | Guid | Immutable |
| Name | string | Required, 1–200 chars |
| Type | CompanyType | Required |
| ContactName | string? | Optional |
| ContactEmail | string? | Optional, RFC-compliant |
| ContactPhone | string? | Optional |
| Notes | string? | Optional |
| Status | CompanyStatus | Starts as Active |
| CreatedAt | DateTimeOffset | Set at creation |

**Behaviors:** `UpdateContact(name, email?, phone?, notes?)`, `Archive()`, `Reactivate()`

> **Note:** A Responsible Company may represent any organization whose work or product a submittal concerns, including the tenant organization itself when work is self-performed.

#### E6 — User

| Attribute | Type | Notes |
|---|---|---|
| UserId | Guid | Immutable |
| Email | string | Required, unique per tenant |
| DisplayName | string | Required, 1–100 chars |
| Role | UserRole | Immutable after creation |
| Status | UserStatus | Starts as Active |
| CreatedAt | DateTimeOffset | Set at creation |
| DeactivatedAt | DateTimeOffset? | Set on deactivation |

**Behaviors:** `Deactivate(at)`, `Reactivate()`

#### E7 — Submittal

| Attribute | Type | Notes |
|---|---|---|
| SubmittalId | Guid | Immutable |
| ProjectId | Guid | Immutable |
| SpecSectionId | Guid | Immutable |
| ResponsibleCompanyId | Guid | Immutable |
| Number | SubmittalNumber | Immutable |
| Title | string | Required, 1–200 chars |
| Type | SubmittalType | Immutable |
| Status | SubmittalStatus | Changed only via state transitions |
| CurrentRevisionId | Guid? | Points to highest-numbered revision; null only between aggregate construction and the first SaveChanges (see Data Model §7.4 EX-01) |
| CreatedAt | DateTimeOffset | Set at creation |
| CreatedByUserId | Guid | Set at creation |
| ClosedAt | DateTimeOffset? | Set when status becomes terminal |

**Behaviors:** `SubmitRevision(byUserId, submittedAt, projectDefaultReviewPeriodDays, documents?)`, `AssignReviewer(reviewerUserId, assignedByUserId, at)`, `ReassignReviewer(newReviewerUserId, reassignedByUserId, at, reason?)`, `RecordDecision(reviewerUserId, decision, comments, at)`, `Acknowledge(acknowledgedByUserId, comments, at)`, `OverrideReturnByDate(newDate, reason, overriddenByUserId, at)`, `SetPlannedReturnByDate(plannedDate)`, `Withdraw(reason, withdrawnByUserId, at)`, `Abandon(reason, abandonedByUserId, at)`, `AddDocument(file)`, `RemoveDocument(documentId)`

> For the Draft branch, `documents` is ignored (documents must already be attached via `AddDocument`). For the RevisionRequired branch, `documents` must be non-empty — the new revision is created with those documents atomically, then submitted.

> The Return-By date is computed inside `SubmitRevision` (CROSS-012): if `PlannedReturnByDate` was set on the current revision, it is used; otherwise it is `submittedAt + projectDefaultReviewPeriodDays` calendar days.

#### E8 — Revision

| Attribute | Type | Notes |
|---|---|---|
| RevisionId | Guid | Immutable |
| SubmittalId | Guid | Immutable |
| RevisionNumber | int | Consecutive, starting at 1 |
| SubmittedAt | DateTimeOffset? | Null while Draft |
| SubmittedByUserId | Guid? | Set on submission |
| ReturnByDate | DateOnly? | Set on submission or override |
| PlannedReturnByDate | DateOnly? | Optional, set before submission |

**Behaviors:** `MarkSubmitted(submittedAt, byUserId, projectDefaultReviewPeriodDays)`, `SetPlannedReturnByDate(date)`, `OverrideReturnByDate(newDate, reason, byUserId, at)`, `AddDocument(file)`, `RemoveDocument(documentId)`

#### E9 — SubmittalDocument

| Attribute | Type | Notes |
|---|---|---|
| DocumentId | Guid | Immutable |
| RevisionId | Guid | Immutable |
| File | FileReference | Set at upload |
| UploadedAt | DateTimeOffset | Set at upload |
| UploadedByUserId | Guid | Set at upload |

**Behaviors:** None — immutable after creation.

#### E10 — Review

| Attribute | Type | Notes |
|---|---|---|
| ReviewId | Guid | Immutable |
| RevisionId | Guid | Immutable |
| ReviewerUserId | Guid | Changed only via reassignment before decision |
| AssignedByUserId | Guid | Set on assignment |
| AssignedAt | DateTimeOffset | Set on assignment |
| Decision | ReviewDecision? | Null until recorded; immutable after |
| Comments | string? | Set with decision; immutable after |
| DecidedAt | DateTimeOffset? | Set with decision |

**Behaviors:** `Reassign(newReviewerUserId, reassignedByUserId, at, reason?)`, `RecordDecision(decision, comments, at)`

`Reassign` updates `ReviewerUserId`, `AssignedByUserId`, `AssignedAt`, and appends a new `ReviewReassignment` record capturing the prior reviewer, new reviewer, actor, timestamp, and reason.

#### E11 — Acknowledgement

| Attribute | Type | Notes |
|---|---|---|
| AcknowledgementId | Guid | Immutable |
| RevisionId | Guid | Immutable |
| AcknowledgedByUserId | Guid | Immutable |
| AcknowledgedAt | DateTimeOffset | Immutable |
| Comments | string? | Immutable |

**Behaviors:** None — immutable after creation.

#### E12 — ReturnByOverride

| Attribute | Type | Notes |
|---|---|---|
| OverrideId | Guid | Immutable |
| RevisionId | Guid | Immutable |
| PriorReturnByDate | DateOnly? | Immutable |
| NewReturnByDate | DateOnly | Immutable |
| Reason | string? | Immutable |
| OverriddenByUserId | Guid | Immutable |
| OverriddenAt | DateTimeOffset | Immutable |

**Behaviors:** None — immutable after creation.

#### E13 — StatusTransition

| Attribute | Type | Notes |
|---|---|---|
| TransitionId | Guid | Immutable |
| SubmittalId | Guid | Immutable |
| RevisionId | Guid? | Set when revision-scoped |
| FromStatus | SubmittalStatus | Immutable |
| ToStatus | SubmittalStatus | Immutable |
| ChangedByUserId | Guid | Immutable |
| ChangedAt | DateTimeOffset | Immutable |
| Reason | string? | Required for Withdrawn and Abandoned |

**Behaviors:** None — immutable after creation.

#### E14 — ReviewReassignment

| Attribute | Type | Notes |
|---|---|---|
| ReassignmentId | Guid | Immutable |
| ReviewId | Guid | Immutable; back-reference to parent Review |
| PriorReviewerUserId | Guid | Immutable; the reviewer being replaced |
| NewReviewerUserId | Guid | Immutable; the replacement reviewer |
| ReassignedByUserId | Guid | Immutable; who performed the reassignment |
| ReassignedAt | DateTimeOffset | Immutable; when |
| Reason | string? | Immutable; optional |

**Behaviors:** None — immutable after creation.

### 4.3 Value Object Definitions

| Value Object | Structure | Comparison | Validation |
|---|---|---|---|
| **V1** SubmittalNumber | SpecSectionCode + Sequence : int | By (SpecSectionCode, Sequence) | Sequence ≥ 1; rendered as `<SpecSectionCode.Code>-<Sequence:D3>` |
| **V2** SpecSectionCode | Code : string | By normalized Code | Whitespace normalized; matches `^\d{2} \d{2} \d{2}$` |
| **V3** FileReference | FileId : Guid | By FileId | FileId ≠ `Guid.Empty`. File metadata (filename, content type, size, storage path, description) is a file-storage capability concern persisted separately (see File Storage Design v2.0); the domain knows only the identifier. |
| **V4** Email | Value : string | By normalized Value | Validated RFC 5322 subset; trimmed and lower-cased on creation; ≤ 254 characters; ≤ 64 characters in local part |
| **V5** CompanyContact | Name : string?, PhoneNumber : string?, Email : Email? | By (Name, PhoneNumber, Email) | At least one field required; name ≤ 100 chars; phone 7–15 digits; email validated via Email VO |

> **Guarantee:** Value objects cannot exist in an invalid state. Constructors reject invalid inputs; no mutation methods exist.

### 4.4 Domain Enumerations

#### SubmittalType

| Value | Meaning |
|---|---|
| ShopDrawing | Fabrication or installation drawings |
| ProductData | Manufacturer product data, cut sheets |
| Sample | Physical or digital material samples |
| Mockup | Full-scale mockups or assemblies |
| OAndM | Operation and maintenance manuals |
| Warranty | Warranty documentation |
| Certification | Compliance certifications |

#### ReviewDecision

| Value | Meaning |
|---|---|
| Approved | Approved as submitted; work may proceed |
| ApprovedAsNoted | Approved with corrections; work may proceed once comments acknowledged |
| ReviseAndResubmit | Rejected for correction; new revision expected |
| Rejected | Fundamentally unacceptable; no revision permitted |

#### SubmittalStatus

| Value | Meaning | Terminal |
|---|---|---|
| Draft | Initial revision prepared, not yet submitted | No |
| Submitted | Awaiting reviewer assignment | No |
| UnderReview | Reviewer assigned, review in progress | No |
| Approved | Approved as submitted | Yes |
| AwaitingAcknowledgement | Approved as noted; acknowledgement pending | No |
| Closed | Approved as noted, acknowledged | Yes |
| RevisionRequired | Revise-and-resubmit decision; next revision owed | No |
| Rejected | Rejected as fundamentally unacceptable | Yes |
| Withdrawn | Submitter withdrew before first submission | Yes |
| Abandoned | Submitter abandoned in Revision Required | Yes |

#### UserRole

| Value | Meaning |
|---|---|
| Submitter | Prepares and submits submittals |
| ProjectManager | Administers projects, assigns reviewers, manages membership |
| TechnicalReviewer | Reviews submittals assigned to them |
| SystemAdministrator | Manages users, companies, spec catalog |

#### UserStatus

| Value | Meaning |
|---|---|
| Active | Can log in and perform actions |
| Deactivated | Cannot log in; historical actions preserved |

#### ProjectStatus

| Value | Meaning |
|---|---|
| Active | Open for new submittals |
| Archived | Closed; existing submittals continue to completion |

#### CompanyStatus

| Value | Meaning |
|---|---|
| Active | Usable in new submittals |
| Archived | Not usable in new submittals; existing references preserved |

#### SpecSectionStatus

| Value | Meaning |
|---|---|
| Active | Usable in new submittals and new project selections |
| Archived | Not usable in new submittals or new project selections; existing references preserved |

#### CompanyType

| Value | Meaning |
|---|---|
| GeneralContractor | Primary contractor (typically the tenant) |
| Subcontractor | Specialized trade contractor |
| Supplier | Material or product supplier |
| Consultant | Design or engineering consultant |
| Other | Any other organization type |

---

## 5. Domain Relationships

### 5.1 Entity Relationships

Reading this table: "Owned" relationships (Project → ProjectSpecSection, Project → ProjectMembership, Submittal → Revision, Submittal → StatusTransition, Revision → {SubmittalDocument, Review, Acknowledgement, ReturnByOverride}, Review → ReviewReassignment) are aggregate-internal — the parent is the only entry point for mutations to the child, and the child does not have its own repository. "Reference" relationships (Submittal → Project, Submittal → SpecSection, Submittal → ResponsibleCompany, Review → User, etc.) are cross-aggregate and expressed by identifier only. See §2.2 and ADR-0017.

| From | To | Relationship | Description |
|---|---|---|---|
| Project | ProjectSpecSection | 1 : * | Owned — Project selects one or more spec sections |
| Project | ProjectMembership | 1 : * | Owned — Project has one or more members |
| Project | Submittal | 1 : * | Reference — Project contains many submittals |
| SpecSection | ProjectSpecSection | 1 : * | Reference — Spec section may be selected by many projects |
| SpecSection | Submittal | 1 : * | Reference — Spec section may be referenced by many submittals |
| ResponsibleCompany | Submittal | 1 : * | Reference — Company may be referenced by many submittals |
| User | ProjectMembership | 1 : * | Reference — User may be a member of many projects |
| User | Submittal | 1 : * | Reference — User is creator, submitter, reviewer, or acknowledger |
| Submittal | Revision | 1 : 1..* | Owned — Submittal always has at least one revision |
| Submittal | StatusTransition | 1 : * | Owned — Submittal has many status transitions |
| Revision | SubmittalDocument | 1 : * | Owned — Revision contains zero or more documents |
| Revision | Review | 1 : 0..1 | Owned — Revision has at most one review |
| Revision | Acknowledgement | 1 : 0..1 | Owned — Revision has at most one acknowledgement |
| Revision | ReturnByOverride | 1 : * | Owned — Revision may have zero or more overrides |
| Review | ReviewReassignment | 1 : * | Owned — Review has zero or more reassignment audit records |

### 5.2 Relationship Cardinality

| Relationship | Cardinality | Notes |
|---|---|---|
| Project — ProjectSpecSection | 1 to 0..* | Zero selected spec sections is valid for a new project |
| Project — ProjectMembership | 1 to 0..* | Zero members is valid for a new project |
| Project — Submittal | 1 to 0..* | Zero submittals is valid for a new project |
| SpecSection — ProjectSpecSection | 1 to 0..* | Spec section may not be selected by any project |
| SpecSection — Submittal | 1 to 0..* | Spec section may not be referenced by any submittal |
| ResponsibleCompany — Submittal | 1 to 0..* | Company may not be referenced by any submittal |
| User — ProjectMembership | 1 to 0..* | User may not be a member of any project |
| User — Review | 1 to 0..* | Reviewer may have zero assigned reviews |
| Submittal — Revision | 1 to 1..* | At least one revision at all times |
| Submittal — StatusTransition | 1 to 1..* | At least one once submitted |
| Revision — SubmittalDocument | 1 to 0..* | At least one required before submission |
| Revision — Review | 1 to 0..1 | At most one review per revision |
| Revision — Acknowledgement | 1 to 0..1 | At most one acknowledgement per revision |
| Revision — ReturnByOverride | 1 to 0..* | Zero or more overrides |
| Review — ReviewReassignment | 1 to 0..* | Zero or more reassignment records per review |

### 5.3 Relationship Constraints

| ID | Constraint |
|---|---|
| **RC-001** | A Submittal's ProjectId must reference an existing Active project. |
| **RC-002** | A Submittal's SpecSectionId must be selected in the project's ProjectSpecSection set. |
| **RC-003** | A Submittal's ResponsibleCompanyId must reference an existing Active company. |
| **RC-004** | A Review's ReviewerUserId must reference a User with the TechnicalReviewer role who is a member of the submittal's project. |
| **RC-005** | A ProjectSpecSection cannot be removed while any submittal references that spec section. |
| **RC-006** | A SpecSection referenced by any submittal cannot be deleted; archiving is always permitted, and existing references remain valid. |
| **RC-007** | A ResponsibleCompany cannot be archived while any Active submittal references it. |
| **RC-008** | A User cannot be deactivated while assigned as the reviewer on any UnderReview submittal. |
| **RC-009** | A Project cannot be archived while it has any non-terminal submittals. |

---

## 6. Domain Rules and Behaviors

### 6.1 Business Rules

Rules that span multiple entities. `CROSS-xxx` rules cross aggregate boundaries (e.g., Submittal → Project, Review → User) and are enforced by the Application layer within a transaction, before the domain operation is invoked. `RULE-xxx` rules describe audit-history retrieval semantics within an aggregate.

| ID | Rule |
|---|---|
| **CROSS-001** | A Submittal's ProjectId references an existing Active Project. |
| **CROSS-002** | A Submittal's SpecSectionId is selected for its Project. |
| **CROSS-003** | A Submittal's ResponsibleCompanyId references an existing Active ResponsibleCompany. |
| **CROSS-004** | A Review's ReviewerUserId references a User with TechnicalReviewer role who is a member of the submittal's project. |
| **CROSS-005** | A ProjectSpecSection cannot be removed while any submittal references it. |
| **CROSS-006** | A SpecSection cannot be deleted while any submittal references it. Archiving is always permitted; an archived spec section cannot be added to new project selections, but existing project selections and existing submittals continue to function normally. |
| **CROSS-007** | A ResponsibleCompany cannot be archived while any Active submittal references it. |
| **CROSS-008** | A User cannot be deactivated while assigned as the reviewer on any UnderReview submittal. |
| **CROSS-009** | A Project cannot be archived while it has any non-terminal submittals. |
| **CROSS-010** | The user performing an action must have the appropriate role and be a member of the submittal's project. |
| **CROSS-011** | A SubmittalNumber is generated uniquely per (ProjectId, SpecSectionCode) and never reused. |
| **CROSS-012** | At submission, the domain computes `Revision.ReturnByDate` as SubmissionDate + `Project.DefaultReviewPeriodDays`, with the submission date counted as day zero. If `Revision.PlannedReturnByDate` is non-null at submission, that planned date is used instead of the computed date. The stored ReturnByDate is never recalculated if `Project.DefaultReviewPeriodDays` later changes. The Application layer supplies `projectDefaultReviewPeriodDays` as an input to the entity; the entity performs the computation and honors `PlannedReturnByDate`. |
| **RULE-ACK-001** | The reviewer's comments acknowledged are those recorded on the revision's Review, retrievable via `Acknowledgement.RevisionId → Revision → Review.Comments`. No copy is stored on the Acknowledgement. This is safe because a Review's Decision and Comments are immutable after recording (INV-RV-001), so retrieval always yields the exact comments that existed at the moment of acknowledgement. |

### 6.2 Domain Invariants

Invariants that must always hold. Enforced by entity methods.

#### Project

| ID | Invariant |
|---|---|
| INV-P-001 | Number is unique per tenant. |
| INV-P-002 | DefaultReviewPeriodDays ≥ 1. |
| INV-P-003 | Number, Name, DefaultReviewPeriodDays, Status are always non-null. |

#### ProjectSpecSection

| ID | Invariant |
|---|---|
| INV-PSS-001 | (ProjectId, SpecSectionId) is unique. |
| INV-PSS-002 | Records are never edited after creation. |

#### ProjectMembership

| ID | Invariant |
|---|---|
| INV-PM-001 | (ProjectId, UserId) is unique. |
| INV-PM-002 | Records are never edited after creation. |

#### SpecSection

| ID | Invariant |
|---|---|
| INV-SS-001 | Code is unique per tenant. |
| INV-SS-002 | Code is a valid SpecSectionCode. |
| INV-SS-003 | Title is non-empty, ≤ 200 characters. |

#### ResponsibleCompany

| ID | Invariant |
|---|---|
| INV-RC-001 | Name is non-empty, ≤ 200 characters. |
| INV-RC-002 | Type is a valid CompanyType. |
| INV-RC-003 | ContactEmail, if present, is RFC 5322-compliant. |

#### User

| ID | Invariant |
|---|---|
| INV-U-001 | Email is unique per tenant. |
| INV-U-002 | Role is immutable after creation. |
| INV-U-003 | Role is exactly one value from UserRole. |
| INV-U-004 | DeactivatedAt is null when Status == Active; non-null when Deactivated. |

#### Submittal

| ID | Invariant |
|---|---|
| INV-S-001 | A Submittal has at least one Revision at all times. |
| INV-S-002 | CurrentRevisionId points to the Revision with the highest RevisionNumber. CurrentRevisionId is null only between aggregate construction and the first SaveChanges, during which the aggregate resolves its current revision as the highest-numbered revision in memory (see Data Model §7.4 EX-01). |
| INV-S-003 | Number is unique within its Project. |
| INV-S-004 | Number is immutable after assignment. |
| INV-S-005 | ProjectId, SpecSectionId, ResponsibleCompanyId, Type are immutable after creation. |
| INV-S-006 | Title is non-empty, ≤ 200 characters. |
| INV-S-007 | Status always equals the derived status of the current revision (see §6.4). |
| INV-S-008 | ClosedAt is null for non-terminal statuses; non-null for terminal statuses. |

#### Revision

| ID | Invariant |
|---|---|
| INV-R-001 | RevisionNumber values within a submittal are consecutive starting at 1. |
| INV-R-002 | Only the initial revision may be in Draft state (SubmittedAt == null). |
| INV-R-003 | ReturnByDate, if non-null, is ≥ SubmittedAt.Date. |
| INV-R-004 | PlannedReturnByDate is only non-null before submission. |
| INV-R-005 | SubmittedAt and SubmittedByUserId are both null (Draft) or both non-null (Submitted). |
| INV-R-006 | A revision that is not the current revision of its submittal is immutable — its documents, review, acknowledgement, and dates cannot be changed. |

#### SubmittalDocument

| ID | Invariant |
|---|---|
| INV-D-001 | File is a valid FileReference. |
| INV-D-002 | Records are never edited after creation. |

#### Review

| ID | Invariant |
|---|---|
| INV-RV-001 | Decision is recorded at most once; once recorded, never changes. |
| INV-RV-002 | Comments is non-empty when Decision is ReviseAndResubmit or Rejected. |
| INV-RV-003 | DecidedAt is non-null iff Decision is non-null. |
| INV-RV-004 | ReviewerUserId references a User with the TechnicalReviewer role. |

#### Acknowledgement

| ID | Invariant |
|---|---|
| INV-ACK-001 | Records are never edited after creation. |

#### ReturnByOverride

| ID | Invariant |
|---|---|
| INV-RBO-001 | Records are never edited after creation. |
| INV-RBO-002 | NewReturnByDate is ≥ the revision's submission date. |

#### ReviewReassignment

| ID | Invariant |
|---|---|
| INV-RR-001 | Records are never edited after creation. |
| INV-RR-002 | PriorReviewerUserId ≠ NewReviewerUserId. |

#### StatusTransition

| ID | Invariant |
|---|---|
| INV-ST-001 | Reason is non-empty when ToStatus is Withdrawn or Abandoned. |
| INV-ST-002 | Records are never edited after creation. |
| INV-ST-003 | FromStatus ≠ ToStatus. |

### 6.3 Domain Operations and Preconditions

| Entity | Operation | Preconditions |
|---|---|---|
| Project | `Archive()` | Status == Active; no non-terminal submittals (CROSS-009) |
| Project | `Reactivate()` | Status == Archived |
| Project | `ChangeDefaultReviewPeriod(newDays)` | newDays ≥ 1 |
| Project | `SelectSpecSection(specSectionId, byUserId, at)` | Spec section exists; Active; not already selected |
| Project | `DeselectSpecSection(specSectionId)` | CROSS-005 (no submittals reference it) |
| Project | `AddMember(userId, byUserId, at)` | User exists; Active; not already member |
| Project | `RemoveMember(userId)` | Member exists |
| SpecSection | `Archive()` | Status == Active |
| SpecSection | `Reactivate()` | Status == Archived |
| SpecSection | `Rename(newTitle)` | Non-empty, ≤ 200 chars |
| ResponsibleCompany | `UpdateContact(...)` | Email, if present, RFC-compliant |
| ResponsibleCompany | `Archive()` | Status == Active; CROSS-007 |
| ResponsibleCompany | `Reactivate()` | Status == Archived |
| User | `Deactivate(at)` | Status == Active; CROSS-008 |
| User | `Reactivate()` | Status == Deactivated |
| Submittal | `SubmitRevision(...)` (rev 1) | Status == Draft; current revision has ≥ 1 document |
| Submittal | `SubmitRevision(...)` (rev N+1) | Status == RevisionRequired; new revision has ≥ 1 document |
| Submittal | `AssignReviewer(...)` | Status == Submitted; reviewer valid (CROSS-004) |
| Submittal | `ReassignReviewer(...)` | Status == UnderReview; review has no decision; new reviewer valid (CROSS-004) |
| Submittal | `RecordDecision(...)` | Status == UnderReview; caller is assigned reviewer; comments non-empty if R&R/Rejected |
| Submittal | `Acknowledge(...)` | Status == AwaitingAcknowledgement; caller has Submitter role |
| Submittal | `OverrideReturnByDate(...)` | Status in {Submitted, UnderReview}; newDate ≥ submission date |
| Submittal | `SetPlannedReturnByDate(date)` | Status == Draft |
| Submittal | `Withdraw(reason)` | Status == Draft; reason non-empty |
| Submittal | `Abandon(reason)` | Status == RevisionRequired; reason non-empty |
| Submittal | `AddDocument(...)` | Current revision not yet submitted |
| Submittal | `RemoveDocument(...)` | Current revision not yet submitted; document belongs to current revision |
| Review | `Reassign(...)` | Decision == null; new reviewer valid (CROSS-004) |
| Review | `RecordDecision(...)` | Decision == null; comments non-empty if R&R/Rejected |

**Failure mode:** Every failed precondition throws a domain exception identifying the rule violated. No state changes. Transaction rolls back.

**Audit-record creation and observability:** audit records — `StatusTransition`, `ReturnByOverride`, `ReviewReassignment` — are created inside the entity method that triggers the state change, as part of the same operation, per ADR-0011. The Submittal's transition methods append a `StatusTransition`; `Revision.OverrideReturnByDate` appends a `ReturnByOverride`; `Review.Reassign` appends a `ReviewReassignment`. Application-layer observability logging and (future) notification emission are performed after the entity operation succeeds and are not part of the domain operation. The unit of work persists the entity graph and its appended audit records atomically.

### 6.4 State Transitions and Lifecycle Rules

#### Submittal States

| State | Meaning | Terminal | Ball in Court |
|---|---|---|---|
| Draft | Initial revision prepared, not yet submitted | No | Submitter |
| Submitted | Awaiting reviewer assignment | No | Project Manager |
| UnderReview | Reviewer assigned, review in progress | No | Reviewer |
| Approved | Approved as submitted | Yes | — |
| AwaitingAcknowledgement | Approved as noted; acknowledgement pending | No | Submitter |
| Closed | Approved as noted, acknowledged | Yes | — |
| RevisionRequired | Revise-and-resubmit decision; next revision owed | No | Submitter |
| Rejected | Rejected as fundamentally unacceptable | Yes | — |
| Withdrawn | Submitter withdrew before first submission | Yes | — |
| Abandoned | Submitter abandoned in Revision Required | Yes | — |

#### Status Derivation

`Submittal.Status` is persisted but always derived from the current revision and pending acknowledgement (INV-S-007).

| Derived Status | Condition |
|---|---|
| Draft | Current revision `SubmittedAt == null` |
| Submitted | Current revision `SubmittedAt != null && Review == null` |
| UnderReview | Current revision `Review != null && Review.Decision == null` |
| Approved | Current revision `Review.Decision == Approved` |
| AwaitingAcknowledgement | Current revision `Review.Decision == ApprovedAsNoted && Acknowledgement == null` |
| Closed | Current revision `Review.Decision == ApprovedAsNoted && Acknowledgement != null` |
| RevisionRequired | Current revision `Review.Decision == ReviseAndResubmit` |
| Rejected | Current revision `Review.Decision == Rejected` |
| Withdrawn | Submittal-level status set by `Withdraw` |
| Abandoned | Submittal-level status set by `Abandon` |

#### State Diagram

#### Transition Table

| ID | From | To | Trigger | Guards | Side Effects |
|---|---|---|---|---|---|
| T1 | Draft | Submitted | `SubmitRevision` (rev 1) | Status == Draft; ≥ 1 document | SubmittedAt, SubmittedByUserId, ReturnByDate set (per CROSS-012); StatusTransition appended |
| T2 | Draft | Withdrawn | `Withdraw(reason)` | Reason non-empty | ClosedAt set; StatusTransition with reason appended |
| T3 | Submitted | UnderReview | `AssignReviewer` | Reviewer valid (CROSS-004) | New Review created; StatusTransition appended |
| T4 | UnderReview | Approved | `RecordDecision(Approved)` | Caller is assigned reviewer | Review.Decision, DecidedAt set; ClosedAt set; StatusTransition appended |
| T5 | UnderReview | AwaitingAcknowledgement | `RecordDecision(ApprovedAsNoted)` | Caller is assigned reviewer | Review.Decision, DecidedAt set; StatusTransition appended |
| T6 | UnderReview | RevisionRequired | `RecordDecision(ReviseAndResubmit, comments)` | Caller is reviewer; comments non-empty | Review.Decision, DecidedAt set; StatusTransition appended |
| T7 | UnderReview | Rejected | `RecordDecision(Rejected, comments)` | Caller is reviewer; comments non-empty | Review.Decision, DecidedAt set; ClosedAt set; StatusTransition appended |
| T8 | AwaitingAcknowledgement | Closed | `Acknowledge` | Caller has Submitter role | New Acknowledgement; ClosedAt set; StatusTransition appended |
| T9 | RevisionRequired | Submitted | `SubmitRevision` (rev N+1) | Current revision has R&R; new revision has ≥ 1 document | New Revision created; SubmittedAt, SubmittedByUserId, ReturnByDate set (per CROSS-012); CurrentRevisionId updated; StatusTransition appended |
| T10 | RevisionRequired | Abandoned | `Abandon(reason)` | Reason non-empty | ClosedAt set; StatusTransition with reason appended |

#### Non-Transition Operations

These change state but not status: `ReassignReviewer`, `OverrideReturnByDate`, `AddDocument`, `RemoveDocument`.

#### Lifecycle Rules

| ID | Rule |
|---|---|
| **STATE-001** | A Submittal's Status is always one of the SubmittalStatus values. |
| **STATE-002** | A Submittal's Status always equals the derived status (per §6.4 Status Derivation). |
| **STATE-003** | A terminal status cannot transition to any other status. |
| **STATE-004** | Every status change creates a StatusTransition record. |
| **STATE-005** | A Submittal in Draft has exactly one Revision with SubmittedAt == null. |
| **STATE-006** | A Submittal in any status other than Draft, Withdrawn, or Abandoned has at least one Revision with SubmittedAt != null. |
| **STATE-007** | A new Revision can only be created when the current revision has ReviseAndResubmit. |
| **STATE-008** | A Revision can only be submitted when it has at least one SubmittalDocument. |
| **STATE-009** | A Reviewer can only be assigned to a revision that has been submitted and has no existing review. |
| **STATE-010** | An Acknowledgement can only be created for a revision whose decision is ApprovedAsNoted. |

---

## 7. Conclusion

This document defines the domain model of the Construction Submittal Tracker. It establishes:

- The concepts that matter to the business (Submittal, Revision, Review, Decision, Acknowledgement) and their supporting concepts.
- The entities with attributes, identities, and behaviors.
- The value objects that capture domain-specific invariants.
- The enumerations that constrain domain values.
- The relationships between entities, including aggregate ownership and cross-aggregate references.
- The business rules, invariants, operations, and state transitions that govern the domain.

The model is a rich domain model: entities own their behavior and enforce their own invariants. Cross-aggregate rules are enforced at the application layer within a transaction. The domain applies aggregate-root discipline for transactional consistency — Submittal and Project are aggregate roots, and each is the sole entry point for mutations to its owned graph — while deliberately excluding domain events, named domain services, specifications, bounded contexts, event sourcing, and CQRS. See §2.2 and ADR-0017 for the pattern rationale.

The next document, the Data Model Document, will translate these concepts into SQL Server tables, columns, keys, and indexes, mapping each entity and value object to its persistence structure and enforcing structural invariants (uniqueness, foreign keys) at the database level.

---

*End of document.*
