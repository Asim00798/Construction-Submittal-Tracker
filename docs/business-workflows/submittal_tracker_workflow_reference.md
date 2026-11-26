# Construction Submittal Tracker

## Workflow Reference — Role Dependencies, State Machines, and Technical Flows

| Document Information | Details |
|---|---|
| **Document Type** | Workflow Reference (consolidated) |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 2.1 (consolidates Role Dependency and Activation Workflow v1.0 and Technical Workflow v1.0; corrects §5.1.3, §6.1, §7.2, §7.5, §7.7) |
| **Status** | Initial Specification |
| **Aligned With** | Business Model v1.9, Technical Requirements Document v1.3, Domain Model v1.2, Domain Design v1.0, Architecture Design v2.1, Module Design v1.2, ADR-0011, ADR-0017 |
| **Position in Document Set** | Companion to Business Model and Domain Model |

---

## Table of Contents

1. [Document Overview](#1-document-overview)
   - [1.1 Purpose](#11-purpose)
   - [1.2 Scope](#12-scope)
   - [1.3 References](#13-references)
2. [Role Dependency Model](#2-role-dependency-model)
   - [2.1 The Dependency Principle](#21-the-dependency-principle)
   - [2.2 Role Dependency Graph](#22-role-dependency-graph)
   - [2.3 Dependency Edges](#23-dependency-edges)
3. [Structural Views](#3-structural-views)
   - [3.1 Conceptual Entity Relationships](#31-conceptual-entity-relationships)
   - [3.2 Aggregate Ownership Map](#32-aggregate-ownership-map)
   - [3.3 Module Dependency Map](#33-module-dependency-map)
4. [State Machines](#4-state-machines)
   - [4.1 Submittal State Machine](#41-submittal-state-machine)
   - [4.2 Revision Lifecycle](#42-revision-lifecycle)
   - [4.3 Review Lifecycle](#43-review-lifecycle)
   - [4.4 Full Lifecycle Overview](#44-full-lifecycle-overview)
   - [4.5 Submittal Status Derivation](#45-submittal-status-derivation)
5. [Activation Sequences](#5-activation-sequences)
   - [5.1 Cold-Start Sequence (First Deployment)](#51-cold-start-sequence-first-deployment)
   - [5.2 Steady-State Sequences](#52-steady-state-sequences)
6. [Role Activation Gates](#6-role-activation-gates)
   - [6.1 System Administrator](#61-system-administrator)
   - [6.2 Project Manager](#62-project-manager)
   - [6.3 Submitter](#63-submitter)
   - [6.4 Technical Reviewer](#64-technical-reviewer)
7. [Use-Case Sequence Diagrams](#7-use-case-sequence-diagrams)
   - [7.1 Create Submittal](#71-create-submittal)
   - [7.2 Submit Initial Revision](#72-submit-initial-revision)
   - [7.3 Assign Reviewer](#73-assign-reviewer)
   - [7.4 Reassign Reviewer](#74-reassign-reviewer)
   - [7.5 Record Decision — All Paths](#75-record-decision--all-paths)
   - [7.6 Acknowledge Approved-As-Noted](#76-acknowledge-approved-as-noted)
   - [7.7 Create Revision (after Revise-and-Resubmit)](#77-create-revision-after-revise-and-resubmit)
   - [7.8 Override Return-By Date](#78-override-return-by-date)
   - [7.9 Withdraw (from Draft)](#79-withdraw-from-draft)
   - [7.10 Abandon (from RevisionRequired)](#710-abandon-from-revisionrequired)
   - [7.11 Add Document](#711-add-document)
   - [7.12 Download Document](#712-download-document)
8. [Authorization Flows](#8-authorization-flows)
   - [8.1 Authorization Decision Flow](#81-authorization-decision-flow)
   - [8.2 Reviewer Validation on Assignment](#82-reviewer-validation-on-assignment)
9. [Audit Trail Flows](#9-audit-trail-flows)
   - [9.1 StatusTransition — Triggered on Every State Change](#91-statustransition--triggered-on-every-state-change)
   - [9.2 ReturnByOverride — Triggered on Override](#92-returnbyoverride--triggered-on-override)
   - [9.3 ReviewReassignment — Triggered on Reassign](#93-reviewreassignment--triggered-on-reassign)
10. [Blocked Actions and Upstream Responsibility](#10-blocked-actions-and-upstream-responsibility)
    - [10.1 What "Blocked" Means](#101-what-blocked-means)
    - [10.2 Dependency Failure Points](#102-dependency-failure-points)
    - [10.3 How the System Should Communicate Blockage](#103-how-the-system-should-communicate-blockage)
11. [Ball-in-Court as a Dependency Expression](#11-ball-in-court-as-a-dependency-expression)
    - [11.1 Every Status Has a Responsible Role](#111-every-status-has-a-responsible-role)
    - [11.2 The Dependency Chain in a Live Submittal](#112-the-dependency-chain-in-a-live-submittal)
12. [Terminal States](#12-terminal-states)
13. [Anti-Patterns and Common Failures](#13-anti-patterns-and-common-failures)
    - [13.1 Skipped Dependency Steps](#131-skipped-dependency-steps)
    - [13.2 Orphaned Dependencies](#132-orphaned-dependencies)
    - [13.3 Role Collision Attempts](#133-role-collision-attempts)
14. [Notes on Scenarios Not Shown](#14-notes-on-scenarios-not-shown)
15. [Conclusion](#15-conclusion)

---

## 1. Document Overview

### 1.1 Purpose

This document consolidates two complementary views of the Submittal Tracker's operational behavior:

1. **The role dependency model** — which roles must act before other roles can act, in what order, and how the cold-start and steady-state sequences unfold. This answers the question: *when can each role first act, and what must exist before each role becomes useful.*

2. **The technical workflow model** — the structural views (entity relationships, aggregate ownership, module dependencies), state machines, use-case sequence diagrams, authorization flows, and audit trail flows that describe how the system behaves at each step.

The two views are complementary. The role dependency model describes the **"who"** — the ordering of actors. The technical workflow model describes the **"how"** — the mechanics of state transitions, entity ownership, and use-case execution. Neither alone is sufficient: the role model without the technical model is abstract; the technical model without the role model loses the activation structure that makes the workflows possible.

The Business Model document describes the submittal management process and who performs each step. The Domain Model document defines the domain rules and state machine. This document answers the complementary question of how those roles and rules interact in concrete operational sequences and technical flows.

### 1.2 Scope

**In scope:**

- Role activation prerequisites — what must exist before each role can perform its responsibilities.
- Cold-start sequencing for a new deployment; steady-state sequences for new projects, new users, and new submittals.
- Structural views — entity relationships, aggregate ownership, module dependencies.
- State machines — submittal, revision, review lifecycles.
- Use-case sequence diagrams — every use case from the Technical Requirements and Domain Model.
- Authorization and audit flows.
- Blocking conditions — what happens when an upstream role has not yet acted.
- The relationship between role dependency and the ball-in-court status model.

**Out of scope:**

- The submittal lifecycle rules themselves (Business Model §8, Domain Model §6.4) — this document references them.
- Authorization enforcement mechanics (Security Design).
- User interface flows and screen design (Presentation Design).
- Deployment procedures (Deployment & Operations Document).
- Persistence implementation (Infrastructure Design).

### 1.3 References

| Reference | Purpose |
|---|---|
| **Business Model v1.9** | Defines the four application roles and their responsibilities; describes the submittal lifecycle process. |
| **Technical Requirements Document v1.3** | Defines functional requirements per role (TR-FR-001 through TR-FR-079) and technical constraints. |
| **Domain Model v1.2** | Defines domain entities, invariants, state machine, and cross-aggregate rules. |
| **Domain Design v1.0** | Defines entity conventions, value objects, state transition patterns, and audit record creation. |
| **Architecture Design v2.1** | Establishes layer responsibilities, dependency direction, and module organization. |
| **Module Design v1.2** | Defines which module owns each entity and how modules interact. |
| **ADR-0011** | Establishes that audit records are created inside domain methods. |
| **ADR-0017** | Establishes the aggregate-root discipline and partial-class organization used by the domain. |

> **Precedence.** Where this document appears to contradict the Business Model or Technical Requirements, those documents win. Where it appears to contradict the Domain Model, the Domain Model wins. This document formalizes their role ordering and technical flow consequences.

---

## 2. Role Dependency Model

### 2.1 The Dependency Principle

Submittal Tracker recognizes four application roles. Each role owns a specific set of entities and actions, per Business Model §7 and TRD §3.1. Every role depends on at least one upstream role having acted first.

The dependency principle is:

> **No role can act on an entity it does not own until the role that owns that entity has created it.**

This produces a strict dependency graph. The graph is not a workflow per se — it is the precondition structure that makes any workflow possible. The submittal lifecycle described in Business Model §8.2 unfolds only after all upstream dependencies have been satisfied.

The graph has the following consequences:

- The **System Administrator** is the only role that can act on a system with no data. No other role can produce value until the System Administrator has provisioned accounts, seeded the specification catalog, and registered at least one responsible company.
- The **Project Manager** cannot create a project until a System Administrator has created the Project Manager's user account and populated the specification catalog.
- The **Submitter** cannot create a submittal until a Project Manager has created a project, selected the relevant specification sections, and added the Submitter to the project's members.
- The **Technical Reviewer** cannot record a decision until a Submitter has submitted a revision and a Project Manager has assigned the reviewer to it.

These dependencies are enforced structurally — the domain enforces them via foreign keys and cross-aggregate checks; the application layer enforces them via CROSS-xxx rules; the presentation layer enforces them via authorization policies and input validation. This document describes the dependency structure that those mechanisms implement.

### 2.2 Role Dependency Graph

The following graph shows which roles create the entities that other roles depend on. An arrow from Role A to Role B means "Role B cannot perform its primary responsibilities until Role A has created at least one of the entity types listed on the arrow."

```text
    ┌──────────────────────────┐
    │  System Administrator    │
    │                          │
    │  Owns:                   │
    │  · User accounts         │
    │  · Responsible Companies │
    │  · Spec Section catalog  │
    └────────────┬─────────────┘
                 │
                 │  creates: users (all roles),
                 │           companies,
                 │           spec sections
                 ▼
    ┌──────────────────────────┐
    │    Project Manager       │
    │                          │
    │  Owns:                   │
    │  · Projects              │
    │  · Project membership    │
    │  · Spec-section selection│
    │  · Reviewer assignment   │
    └────────────┬─────────────┘
                 │
                 │  creates: projects,
                 │           project membership,
                 │           spec-section selections,
                 │           reviewer assignments
                 ▼
    ┌──────────────────────────┐         ┌──────────────────────────┐
    │       Submitter          │         │   Technical Reviewer     │
    │                          │         │                          │
    │  Owns:                   │         │  Owns:                   │
    │  · Submittals            │         │  · Review decisions      │
    │  · Revisions             │         │  · Review comments       │
    │  · Documents             │         │  · Reassignment actions  │
    │  · Acknowledgements      │         │                          │
    └──────────────────────────┘         └──────────────────────────┘
                 │                                    ▲
                 │  creates: submittal revisions      │
                 │  that require reviewer assignment  │
                 └────────────────────────────────────┘
                        (reviewer cannot act until
                         submitter has submitted and
                         PM has assigned)
```

The graph is **acyclic**. Every role except the System Administrator has at least one upstream dependency. No role depends on a downstream role.

### 2.3 Dependency Edges

Each edge in the graph corresponds to one or more entity types and one or more actions that the downstream role cannot perform without them.

| Edge | Upstream Entity | Downstream Action Blocked Without It |
|---|---|---|
| System Administrator → Project Manager | User account with role ProjectManager | Project Manager cannot log in. |
| System Administrator → Project Manager | Spec Section catalog (at least one entry) | Project Manager cannot select spec sections for a project. |
| System Administrator → Submitter | User account with role Submitter | Submitter cannot log in. |
| System Administrator → Technical Reviewer | User account with role TechnicalReviewer | Reviewer cannot log in. |
| System Administrator → Submitter | Responsible Company (at least one entry) | Submitter cannot create a submittal — every submittal requires a responsible company. |
| Project Manager → Submitter | Project | Submitter cannot create a submittal — every submittal belongs to a project. |
| Project Manager → Submitter | Project Spec Section selection | Submitter cannot create a submittal — every submittal references a spec section selected for its project (RC-002). |
| Project Manager → Submitter | Project Membership (the submitter's) | Submitter cannot act within the project — TR-FR-008 restricts project data to project members. |
| Project Manager → Technical Reviewer | Project Membership (the reviewer's) | Reviewer cannot be assigned — TR-FR-041 restricts reviewer assignment to project-member reviewers. |
| Project Manager → Technical Reviewer | Reviewer assignment on a specific revision | Reviewer cannot record a decision — TR-FR-006 restricts decision recording to the assigned reviewer. |
| Submitter → Technical Reviewer | Submitted revision (Status = Submitted) | Reviewer cannot act — there is no revision in a reviewable state. |

The System Administrator to all downstream roles is the dominant edge: no role can begin without it. Every other edge gates a specific action on a specific entity.

---

## 3. Structural Views

The following diagrams provide the structural model — entity relationships, aggregate ownership, and module dependencies — that the role model operates on. They are the technical substrate on which the role dependencies rest.

### 3.1 Conceptual Entity Relationships

```mermaid
erDiagram
    PROJECT ||--o{ SPEC_SECTION_SELECTION : "selects"
    PROJECT ||--o{ PROJECT_MEMBERSHIP : "has"
    PROJECT ||--o{ SUBMITTAL : "contains"
    SPEC_SECTION ||--o{ SPEC_SECTION_SELECTION : "selected in"
    SPEC_SECTION ||--o{ SUBMITTAL : "categorizes"
    RESPONSIBLE_COMPANY ||--o{ SUBMITTAL : "pertains to"
    USER ||--o{ PROJECT_MEMBERSHIP : "belongs to"
    USER ||--o{ SUBMITTAL : "creates"
    USER ||--o{ REVIEW : "reviews"

    SUBMITTAL ||--|{ REVISION : "has"
    SUBMITTAL ||--o{ STATUS_TRANSITION : "audited by"
    REVISION ||--o{ SUBMITTAL_DOCUMENT : "contains"
    REVISION ||--o| REVIEW : "evaluated by"
    REVISION ||--o| ACKNOWLEDGEMENT : "acknowledged by"
    REVISION ||--o{ RETURN_BY_OVERRIDE : "overridden by"
    REVIEW ||--o{ REVIEW_REASSIGNMENT : "reassigned by"

    PROJECT {
        Guid ProjectId PK
        string Number
        int DefaultReviewPeriodDays
        string Status
    }
    SPEC_SECTION {
        Guid SpecSectionId PK
        string Code
        string Title
    }
    RESPONSIBLE_COMPANY {
        Guid CompanyId PK
        string Name
        string Type
    }
    USER {
        Guid UserId PK
        string Email
        string Role
    }
    SUBMITTAL {
        Guid SubmittalId PK
        Guid ProjectId FK
        Guid SpecSectionId FK
        Guid ResponsibleCompanyId FK
        string Number
        string Status
        Guid CurrentRevisionId FK
    }
    REVISION {
        Guid RevisionId PK
        Guid SubmittalId FK
        int RevisionNumber
        datetime SubmittedAt
        date ReturnByDate
    }
    REVIEW {
        Guid ReviewId PK
        Guid RevisionId FK
        Guid ReviewerUserId FK
        string Decision
    }
    ACKNOWLEDGEMENT {
        Guid AcknowledgementId PK
        Guid RevisionId FK
        Guid AcknowledgedByUserId FK
    }
    SUBMITTAL_DOCUMENT {
        Guid DocumentId PK
        Guid RevisionId FK
        string FileName
    }
    STATUS_TRANSITION {
        Guid TransitionId PK
        Guid SubmittalId FK
        string FromStatus
        string ToStatus
    }
    RETURN_BY_OVERRIDE {
        Guid OverrideId PK
        Guid RevisionId FK
        date NewReturnByDate
    }
    REVIEW_REASSIGNMENT {
        Guid ReassignmentId PK
        Guid ReviewId FK
        Guid PriorReviewerUserId
        Guid NewReviewerUserId
    }
    PROJECT_MEMBERSHIP {
        Guid ProjectId PK
        Guid UserId PK
    }
    SPEC_SECTION_SELECTION {
        Guid ProjectId PK
        Guid SpecSectionId PK
    }
```

### 3.2 Aggregate Ownership Map

```mermaid
flowchart TB
    subgraph SUBMITTAL_AGG["Submittal aggregate (owned)"]
        SUB[Submittal]
        REV[Revision]
        DOC[SubmittalDocument]
        REVW[Review]
        ACK[Acknowledgement]
        RBO[ReturnByOverride]
        RR[ReviewReassignment]
        ST[StatusTransition]

        SUB -->|owns 1..*| REV
        REV -->|owns 0..*| DOC
        REV -->|owns 0..1| REVW
        REV -->|owns 0..1| ACK
        REV -->|owns 0..*| RBO
        REVW -->|owns 0..*| RR
        SUB -->|owns 0..*| ST
    end

    subgraph PROJECT_AGG["Project aggregate (owned)"]
        PRJ[Project]
        PSS[ProjectSpecSection]
        PM[ProjectMembership]

        PRJ -->|owns 0..*| PSS
        PRJ -->|owns 0..*| PM
    end

    subgraph STANDALONE["Standalone aggregates"]
        USR[User]
        SS[SpecSection]
        RC[ResponsibleCompany]
    end

    SUB -.->|references by Id| PRJ
    SUB -.->|references by Id| SS
    SUB -.->|references by Id| RC
    REVW -.->|references by Id| USR
    ACK -.->|references by Id| USR
    PM -.->|references by Id| USR
    PSS -.->|references by Id| SS
```

### 3.3 Module Dependency Map

```mermaid
flowchart LR
    subgraph Submittals
        S[Submittal aggregate]
    end
    subgraph Projects
        P[Project aggregate]
    end
    subgraph Users
        U[User aggregate]
    end
    subgraph SpecSections
        SS[SpecSection aggregate]
    end
    subgraph Companies
        RC[ResponsibleCompany aggregate]
    end
    subgraph Common
        C[Exceptions, EntityBase, FileReference]
    end

    S -->|reads by Id| P
    S -->|reads by Id| U
    S -->|reads by Id| SS
    S -->|reads by Id| RC
    S --> C
    P -->|reads by Id| U
    P -->|reads by Id| SS
    P --> C
    U --> C
    SS --> C
    RC --> C
```

---

## 4. State Machines

The state machines below describe how each entity type moves through its lifecycle. The Submittal state machine is the core; revision and review lifecycles are subordinate. Every transition in the submittal state machine corresponds to a role action in the role dependency model — the mapping is made explicit in [§11](#11-ball-in-court-as-a-dependency-expression).

### 4.1 Submittal State Machine

```mermaid
stateDiagram-v2
    [*] --> Draft : Create
    Draft --> Submitted : SubmitRevision [has ≥1 document]
    Draft --> Withdrawn : Withdraw(reason)
    Submitted --> UnderReview : AssignReviewer [reviewer valid]
    UnderReview --> Approved : RecordDecision(Approved)
    UnderReview --> AwaitingAcknowledgement : RecordDecision(ApprovedAsNoted)
    UnderReview --> RevisionRequired : RecordDecision(ReviseAndResubmit) [comments required]
    UnderReview --> Rejected : RecordDecision(Rejected) [comments required]
    AwaitingAcknowledgement --> Closed : Acknowledge
    RevisionRequired --> Submitted : SubmitRevision (N+1) [has ≥1 document]
    RevisionRequired --> Abandoned : Abandon(reason)

    Approved --> [*] : Terminal
    Closed --> [*] : Terminal
    Rejected --> [*] : Terminal
    Withdrawn --> [*] : Terminal
    Abandoned --> [*] : Terminal
```

### 4.2 Revision Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Draft : Revision N created (with Submittal on N=1)
    Draft --> Submitted : MarkSubmitted [Return-By computed]
    Submitted --> UnderReview : Review created via AssignReviewer
    UnderReview --> Decided : Review.RecordDecision (any of 4 decisions)
    Decided --> [*] : Immutable thereafter

    state Draft {
        [*] --> Editable
        Editable : Add/Remove Documents
        Editable : SetPlannedReturnByDate
    }

    state Submitted {
        [*] --> AwaitingReviewer
        AwaitingReviewer : Return-By override allowed
    }

    state Decided {
        Approved
        ApprovedAsNoted
        ReviseAndResubmit
        Rejected
    }
```

### 4.3 Review Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Assigned : AssignReviewer
    Assigned --> Assigned : ReassignReviewer [no decision yet]
    Assigned --> Decided : RecordDecision
    Decided --> [*]

    note right of Assigned
        Reassignment recorded as ReviewReassignment audit entry
    end note

    note right of Decided
        Decision is immutable once recorded.
        Comments required for ReviseAndResubmit and Rejected.
    end note
```

### 4.4 Full Lifecycle Overview

```mermaid
flowchart TD
    C[Submittal Created] --> D[Draft / Revision 1]
    D --> S1[Submitted / Revision 1]
    S1 --> UR1[UnderReview / Revision 1]
    UR1 -->|Approved| A[Approved]
    UR1 -->|ApprovedAsNoted| AA[AwaitingAcknowledgement]
    UR1 -->|ReviseAndResubmit| RR1[RevisionRequired]
    UR1 -->|Rejected| R[Rejected]
    AA -->|Acknowledge| CL[Closed]
    RR1 -->|Create Revision 2| S2[Submitted / Revision 2]
    S2 --> UR2[UnderReview / Revision 2]
    UR2 -->|Approved| A
    UR2 -->|ApprovedAsNoted| AA
    UR2 -->|ReviseAndResubmit| RR2[RevisionRequired]
    UR2 -->|Rejected| R

    D -.->|Withdraw| W[Withdrawn]
    RR1 -.->|Abandon| AB[Abandoned]
    RR2 -.->|Abandon| AB

    style A fill:#c8e6c9
    style CL fill:#c8e6c9
    style R fill:#ffcdd2
    style W fill:#ffcdd2
    style AB fill:#ffcdd2
```

### 4.5 Submittal Status Derivation

The submittal's status is derived from the current revision and pending acknowledgement, per Domain Model INV-S-007. This is the technical specification of the derivation; [§11](#11-ball-in-court-as-a-dependency-expression) presents the same data from the role-dependency perspective.

```mermaid
flowchart LR
    A[Current Revision] --> B{SubmittedAt null?}
    B -->|Yes| S1[Status = Draft]
    B -->|No| C{Review null?}
    C -->|Yes| S2[Status = Submitted]
    C -->|No| D{Review.Decision null?}
    D -->|Yes| S3[Status = UnderReview]
    D -->|No| E{Decision}
    E -->|Approved| S4[Status = Approved]
    E -->|ApprovedAsNoted| F{Acknowledgement null?}
    E -->|ReviseAndResubmit| S5[Status = RevisionRequired]
    E -->|Rejected| S6[Status = Rejected]
    F -->|Yes| S7[Status = AwaitingAcknowledgement]
    F -->|No| S8[Status = Closed]
```

---

## 5. Activation Sequences

### 5.1 Cold-Start Sequence (First Deployment)

#### 5.1.1 Overview

Cold start is the initialization sequence that runs exactly once for a new deployment, before any business use of the system is possible. It is entirely the System Administrator's responsibility, plus a minimal Project Manager action to bring the first project into existence.

The cold start produces the minimum viable system state:

- At least one System Administrator account.
- At least one additional user account with role ProjectManager.
- At least one spec section in the catalog.
- At least one responsible company record.

After cold start, the system can be used for business operations, though productive work still requires the Project Manager to create the first project, select relevant spec sections, and add members.

#### 5.1.2 Step-by-Step Initialization

The cold start proceeds in the following order. Steps 1–5 are performed by the System Administrator. Step 6 is performed by a Project Manager once their account exists. Step 7 confirms that all downstream dependencies are satisfied.

##### Step 1 — Seed the System Administrator account

The very first user in a deployment must be a System Administrator. Without one, no other user can be created (TR-FR-011: user creation requires the System Administrator role). The deployment must seed this first account through a startup mechanism, since it cannot be created through the application.

- **Precondition:** None.
- **Produces:** A working System Administrator login.
- **Unblocks:** Everything.

##### Step 2 — Seed the spec section catalog

The System Administrator populates the tenant-wide catalog of CSI specification sections (TR-FR-023). This catalog is reference data — projects select from it; submittals reference sections that are selected.

> **Recommendation:** populate the catalog before creating any non-admin accounts. The Project Manager's first productive task will be project creation, which requires selecting spec sections. A Project Manager who logs in to an empty catalog cannot complete their first use case.

- **Precondition:** A System Administrator account.
- **Produces:** A usable specification catalog.
- **Unblocks:** Project Manager's spec-section selection during project setup.

##### Step 3 — Register responsible companies

The System Administrator registers at least one ResponsibleCompany (TR-FR-020). This represents the external organizations whose work or products submittals concern — including the tenant organization itself when work is self-performed (TR-FR-021).

> **Recommendation:** register the tenant organization as a responsible company during cold start, so that self-performed submittals are possible from day one.

- **Precondition:** A System Administrator account.
- **Produces:** At least one responsible company.
- **Unblocks:** Submittal creation (every submittal requires a company, RC-003).

##### Step 4 — Provision the first Project Manager account

The System Administrator creates a user account with role ProjectManager, using TR-FR-010's mechanism (email, display name, role, initial password). The initial credentials are communicated out-of-band.

- **Precondition:** A System Administrator account.
- **Produces:** A working Project Manager login.
- **Unblocks:** Project creation — the Project Manager's first action.

##### Step 5 — Provision the first Submitter and Technical Reviewer accounts

The System Administrator creates at least one user account per remaining role. These accounts cannot act until the Project Manager adds them to a project (see Step 6). Creating them now completes the provisioning dependency so the Project Manager can add them as members in Step 6.

- **Precondition:** A System Administrator account.
- **Produces:** Submitter and Technical Reviewer logins.
- **Unblocks:** Project membership assignment by the Project Manager (in Step 6).

##### Step 6 — Create the first project and add members

The Project Manager logs in and performs the following operations, per Business Model §8.1:

- Creates the first project via `ProjectsService.CreateProjectAsync`. At a minimum, this requires a project number, name, and default review period in calendar days.
- Selects at least one spec section from the catalog for the project (TR-FR-024).
- Adds the Submitter and Technical Reviewer (provisioned in Step 5) as project members (TR-FR-015).

> **Note:** only the Project Manager can perform project membership additions — the System Administrator cannot (TR-FR-015, Security Design `ProjectManagerOnly` policy). The cold start therefore requires a Project Manager to be actively involved, not just provisioned.

- **Precondition:** A Project Manager account; spec section catalog populated; Submitter and Technical Reviewer accounts exist.
- **Produces:** A working project, ready for business use.
- **Unblocks:** Submittal creation.

##### Step 7 — Confirm all downstream dependencies are satisfied

The system is now operational. A Submitter can create a submittal (project membership exists, spec section is selected, responsible company exists). A Technical Reviewer can be assigned once the Submitter submits a revision. Every role can act within its scope.

#### 5.1.3 Unblock Map

The following table shows, for each cold-start step, which downstream operations become available when that step completes.

| After Completing Step... | The Following Becomes Possible |
|---|---|
| **1.** System Administrator account seeded | System Administrator can log in and provision users, companies, and spec sections. |
| **2.** Spec section catalog populated | *(no change — requires a project to have effect)* |
| **3.** Responsible companies registered | *(no change — requires a project to have effect)* |
| **4.** First Project Manager account provisioned | Project Manager can log in. |
| **5.** Submitter and Technical Reviewer accounts provisioned | System Administrator has completed provisioning; Project Manager can now add these users to a project as members (per TR-FR-015 — membership is Project Manager territory, not System Administrator territory). |
| **6.** First project created with members added | Project Manager has a working project; Submitter and Technical Reviewer can act within it. |
| **7.** Confirm dependencies satisfied | System can be used for business — submittals may be created and reviewed. |

Note the dependency compression between steps 2, 3, and 6. Steps 2 and 3 produce data that only becomes useful when step 6 (project creation) happens. If an implementation attempts to sequence step 6 before steps 2 or 3, the Project Manager's actions will fail — either because no spec section can be selected or because the first submittal cannot reference a company. The cold start is not complete until steps 1, 2, 3, 4, and 5 are all done — at which point the Project Manager can execute step 6 without encountering a blocked action.

Note also that step 6 requires active Project Manager involvement. The System Administrator cannot perform step 6's membership operations — adding project members is a `ProjectManagerOnly` action (TR-FR-015). A deployment that expects unattended SysAdmin-only setup will stall at step 5; the operational assumption must be that a Project Manager is available to complete step 6.

#### 5.1.4 Cold-Start Checklist

The following checklist is intended for operational use — for a deployment team preparing a new installation.

- [ ] A System Administrator account exists and can log in.
- [ ] The spec section catalog contains every section the tenant expects to use.
- [ ] The tenant organization is registered as a responsible company if any work is self-performed.
- [ ] At least one external responsible company is registered if any work is subcontracted.
- [ ] At least one Project Manager account has been provisioned and can log in.
- [ ] At least one Submitter account has been provisioned.
- [ ] At least one Technical Reviewer account has been provisioned.
- [ ] The Project Manager has logged in and completed Step 6: created the first project, selected spec sections, and added the Submitter and Technical Reviewer as project members. *(Note: this step cannot be performed by the System Administrator — see [§5.1.2 Step 6](#step-6--create-the-first-project-and-add-members).)*
- [ ] A dry-run submittal has been created and submitted successfully (verification).

### 5.2 Steady-State Sequences

After cold start, the system operates in steady state. Each role's actions remain gated by upstream dependencies, but the dependencies are satisfied incrementally rather than being completed once. Three steady-state sequences recur throughout the life of the deployment.

#### 5.2.1 New Project Setup

Every new construction project follows a fixed activation sequence.

| Actor | Action | Unblocks |
|---|---|---|
| Project Manager | Create project (`ProjectsService.CreateProjectAsync`) | Project exists; spec sections may be selected. |
| Project Manager | Select relevant spec sections from catalog (`SelectSpecSection`) | Submittals may reference those sections. |
| Project Manager | Add Submitter and Technical Reviewer accounts as project members (`AddMember`) | Those users may act within the project. |
| Submitter | *(No action yet — waiting on submittal creation task.)* | — |

*(Submittal lifecycle then proceeds per Business Model §8.)*

The key dependency: a Project Manager who creates a project but does not select spec sections produces a project that is unusable for submittal creation. A Project Manager who adds no members produces a project that no other role can act within. Both are partial setups — the project exists but the dependency chain is broken at the Project Manager's step.

The Project Manager should treat project setup as complete only when:

- Spec sections are selected for every spec section the project will use.
- Submitter and Technical Reviewer members are added before the submittal work begins.

#### 5.2.2 New User Onboarding

Adding a user to an existing project follows a two-step sequence split across two roles.

| Actor | Action | Unblocks |
|---|---|---|
| System Administrator | Provision user account (email, name, role, initial password) | User can log in. |
| System Administrator | Communicate credentials out-of-band | User learns their login. |
| Project Manager | Add user to project membership (per-project, per-user) | User can act within that project. |

The dependency: a provisioned user who is not a project member sees only the projects they were added to — which is none. TR-FR-008 restricts project data access to project members. A Submitter account that exists but has no project membership cannot create a submittal anywhere.

This produces a common operational confusion: *"the account exists but the user can't do anything."* The correct interpretation is that provisioning and project membership are two separate dependencies, performed by two different roles. A new user is not operational until both have happened. The System Administrator is responsible for the first; the Project Manager for the second.

#### 5.2.3 Submittal Lifecycle Activation

Every submittal's lifecycle re-activates the same dependency chain.

| Actor | Action | Unblocks |
|---|---|---|
| Submitter | Create submittal (Draft state) | Submittal exists in Draft; documents may be attached. |
| Submitter | Attach documents (`AddDocument`) | Revision 1 has at least one document (STATE-008 precondition). |
| Submitter | Submit revision (`SubmitRevision`) | Status transitions to Submitted; PM may assign reviewer. |
| Project Manager | Assign Technical Reviewer (`AssignReviewer`) | Status transitions to UnderReview; reviewer may record decision. |
| Technical Reviewer | Record decision (`RecordDecision`) | Status transitions to one of Approved, AwaitingAcknowledgement, RevisionRequired, or Rejected. |

The dependency: after submission, the ball is in the Project Manager's court (per Business Model §8.4). The Submitter cannot advance the submittal further — no action by the Submitter unblocks the reviewer's decision. The dependency chain crosses roles at a boundary that only the Project Manager can cross.

The same pattern holds across revision boundaries. When a reviewer records ReviseAndResubmit, the ball returns to the Submitter (Revision Required status). The Submitter creates revision N+1 and submits it; the PM assigns a reviewer (with the previous reviewer offered as a default suggestion per TR-FR-039, but requiring explicit confirmation per TR-FR-040); the reviewer decides. Every cycle re-crosses the same dependency chain.

---

## 6. Role Activation Gates

For each role, this section states what must exist before the role can perform any of its responsibilities, and what the role produces that unblocks downstream roles.

### 6.1 System Administrator

**Activation gate:** A seeded account (cold-start step 1). No further prerequisites.

Can act on an empty system — is in fact the only role that can.

**Produces:**

- User accounts for all four roles (TR-FR-010).
- Spec section catalog entries (TR-FR-023).
- Responsible company records (TR-FR-020).

**Unblocks:**

- Every other role's first action (via the user account each role needs).
- Project spec-section selection (via the catalog).
- Submittal creation (via the responsible company).

**Downstream gate satisfied:** When at least one account per role exists, the catalog is populated, and at least one responsible company is registered.

**Cannot:**

- Act as another role (each user holds exactly one role per TR-FR-003).
- Create projects (that is Project Manager territory).
- Add users to a project as members — project membership additions are a ProjectManagerOnly action (TR-FR-015, Security Design §5.1). The System Administrator's membership exemption (TR-FR-008) allows reading project data without being a member; it does not allow managing membership.
- Select spec sections for a project, assign reviewers, or perform any project-scoped configuration — those are Project Manager operations.

### 6.2 Project Manager

**Activation gate:** A provisioned Project Manager account; a populated spec section catalog.

Cannot act productively until the System Administrator has done two things: created the account and populated the catalog. A PM logging in to an empty catalog finds that project creation fails at the spec-section-selection step.

**Produces:**

- Projects (`ProjectsService.CreateProjectAsync`).
- Spec section selections per project.
- Project membership additions.
- Reviewer assignments per revision.
- Project-level Return-By date overrides (TR-FR-068, TR-FR-069).

**Unblocks:**

- Submitter's submittal creation (via project membership and spec-section selection).
- Technical Reviewer's decision recording (via reviewer assignment).
- Both Submitter and Technical Reviewer's access to project data (via membership).

**Downstream gate satisfied:** When a project exists, has spec sections selected, and has the relevant Submitter and Technical Reviewer as members.

**Cannot:**

- Override the System Administrator's dependency (e.g., cannot create a project without a catalog entry to select).
- Act on a submittal's content — the PM's role is orchestration, not authorship or decision-making.
- Record review decisions — that is the Technical Reviewer's role.

### 6.3 Submitter

**Activation gate:** A provisioned Submitter account; membership in at least one project; a spec section selected for that project; a responsible company that exists.

Cannot act until three separate upstream actions are complete: System Administrator provisions the account and registers the company; Project Manager adds the submitter to the project and selects spec sections.

**Produces:**

- Submittals (Draft state).
- Documents attached to revisions.
- Submitted revisions.
- Acknowledgements of ApprovedAsNoted decisions.
- Withdrawals (from Draft) and abandonments (from RevisionRequired).

**Unblocks:**

- Project Manager's reviewer assignment (via submitted revisions).
- Technical Reviewer's decision recording (indirectly — the reviewer acts on revisions the submitter produced).

**Downstream gate satisfied:** When a revision is in Submitted state, allowing the PM to assign a reviewer.

**Cannot:**

- Submit without at least one document (STATE-008).
- Acknowledge without an ApprovedAsNoted decision.
- Advance the submittal past Submitted — only the PM can assign a reviewer; only the reviewer can decide.

### 6.4 Technical Reviewer

**Activation gate:** A provisioned Technical Reviewer account; membership in at least one project; explicit assignment by the Project Manager to a specific revision (TR-FR-040).

Cannot act until four upstream actions are complete: SysAdmin provisions the account; PM adds the reviewer to the project; PM assigns the reviewer to a specific revision; the revision is in UnderReview state.

**Produces:**

- Review decisions (Approved, ApprovedAsNoted, ReviseAndResubmit, Rejected).
- Review comments (required for ReviseAndResubmit and Rejected per INV-RV-002).

**Unblocks:**

- Submitter's acknowledgement action (via ApprovedAsNoted decisions).
- Submitter's revision-creation action (via ReviseAndResubmit decisions).
- Terminal closure (via Approved, Rejected — no further action).

**Downstream gate satisfied:** When a decision is recorded, returning the ball to the Submitter (ApprovedAsNoted, ReviseAndResubmit) or terminating the submittal (Approved, Rejected).

**Cannot:**

- Act on a revision not assigned to them (TR-FR-006).
- Record a decision without being a project member (TR-FR-041).
- Reassign a reviewer — that is the PM's responsibility.

---

## 7. Use-Case Sequence Diagrams

The following sequence diagrams show the concrete technical flows for each use case. Each diagram corresponds to a specific role action from the role activation gates in [§6](#6-role-activation-gates).

### 7.1 Create Submittal

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant ProjQ as IProjectQueryService
    participant SSQ as ISpecSectionQueryService
    participant CompQ as ICompanyQueryService
    participant NumGen as SubmittalNumberGenerator
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals (form)
    Ctrl->>Svc: CreateSubmittalAsync(request)
    Svc->>ProjQ: GetByIdAsync(projectId)
    ProjQ-->>Svc: project (must be Active)
    Svc->>SSQ: IsSelectedForProject(projectId, specSectionId)
    SSQ-->>Svc: true
    Svc->>CompQ: GetByIdAsync(companyId)
    CompQ-->>Svc: company (must be Active)
    Svc->>NumGen: NextNumber(projectId, specSectionCode)
    NumGen-->>Svc: SubmittalNumber
    Svc->>Svc: Submittal.Create(...)
    Note over Svc: Revision 1 created in Draft state
    Svc->>Repo: Add(submittal)
    Svc->>UoW: SaveChangesAsync()
    UoW-->>Svc: committed
    Svc-->>Ctrl: CreateSubmittalResult
    Ctrl-->>Submitter: Redirect to Details
```

### 7.2 Submit Initial Revision

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant ProjQ as IProjectQueryService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/submit
    Ctrl->>Svc: SubmitRevisionAsync(id)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal + revision graph
    Svc->>ProjQ: GetByIdAsync(submittal.ProjectId)
    ProjQ-->>Svc: project.DefaultReviewPeriodDays
    Svc->>Svc: submittal.SubmitRevision(byUserId, submittedAt, project.DefaultReviewPeriodDays)
    Note over Svc: Domain computes ReturnByDate per CROSS-012\n(planned ?? submittedAt + days)\nStatusTransition appended. Status = Submitted.
    Svc->>UoW: SaveChangesAsync()
    UoW-->>Svc: committed
    Svc-->>Ctrl: SubmitRevisionResult
    Ctrl-->>Submitter: Redirect to Details
```

### 7.3 Assign Reviewer

```mermaid
sequenceDiagram
    actor PM as ProjectManager
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant UsersQ as IUserQueryService
    participant ProjQ as IProjectQueryService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    PM->>Ctrl: POST /submittals/{id}/assign-reviewer
    Ctrl->>Svc: AssignReviewerAsync(id, reviewerUserId)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>UsersQ: GetByIdAsync(reviewerUserId)
    UsersQ-->>Svc: reviewer.Role == TechnicalReviewer?
    Svc->>ProjQ: IsMember(projectId, reviewerUserId)
    ProjQ-->>Svc: true
    Svc->>Svc: submittal.AssignReviewer(reviewerUserId, assignedByUserId, at)
    Note over Svc: Review created, StatusTransition appended,\nStatus = UnderReview
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>PM: Redirect to Details
```

### 7.4 Reassign Reviewer

```mermaid
sequenceDiagram
    actor PM as ProjectManager
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant UsersQ as IUserQueryService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    PM->>Ctrl: POST /submittals/{id}/reassign-reviewer
    Ctrl->>Svc: ReassignReviewerAsync(id, newReviewerId, reason)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>UsersQ: GetByIdAsync(newReviewerId)
    UsersQ-->>Svc: new reviewer valid
    Svc->>Svc: submittal.ReassignReviewer(...)
    Note over Svc: Review.Reassign appends ReviewReassignment audit\nReviewerUserId updated. Status unchanged (UnderReview).
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>PM: Redirect to Details
```

### 7.5 Record Decision — All Paths

```mermaid
sequenceDiagram
    actor Reviewer
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Reviewer->>Ctrl: POST /submittals/{id}/decision
    Ctrl->>Svc: RecordDecisionAsync(id, decision, comments)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph

    alt not the assigned reviewer
        Svc-->>Ctrl: AuthorizationException
        Ctrl-->>Reviewer: 403
    else
        Svc->>Svc: submittal.RecordDecision(reviewerUserId, decision, comments, at)
        Note over Svc: Domain enforces (1) assigned reviewer,\n(2) comments required for ReviseAndResubmit/Rejected,\n(3) status transitions atomically with audit append.

        alt domain throws (InvariantViolationException or PreconditionFailedException)
            Svc-->>Ctrl: Domain exception
            Ctrl-->>Reviewer: 400 with message
        else
            Note over Svc: Review.Decision set, StatusTransition appended.\nStatus -> one of Approved / AwaitingAcknowledgement /\nRevisionRequired / Rejected, per decision.
            Svc->>UoW: SaveChangesAsync()
            Ctrl-->>Reviewer: Redirect to Details
        end
    end
```

### 7.6 Acknowledge Approved-As-Noted

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/acknowledge
    Ctrl->>Svc: AcknowledgeAsync(id, comments)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>Svc: submittal.Acknowledge(...)
    Note over Svc: Acknowledgement created, StatusTransition appended.\nStatus -> Closed. ClosedAt set.
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>Submitter: Redirect to Details
```

### 7.7 Create Revision (after Revise-and-Resubmit)

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant ProjQ as IProjectQueryService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/revisions
    Ctrl->>Svc: SubmitRevisionAsync(id, documents)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph (N revisions)
    Svc->>Svc: Validate current.Review.Decision == ReviseAndResubmit
    Svc->>ProjQ: GetByIdAsync(submittal.ProjectId)
    ProjQ-->>Svc: project.DefaultReviewPeriodDays
    Svc->>Svc: submittal.SubmitRevision(byUserId, submittedAt, project.DefaultReviewPeriodDays, documents)
    Note over Svc: Revision N+1 created in Submitted state\nwith own ReturnByDate (computed per CROSS-012).\nCurrentRevisionId updated.\nStatusTransition appended (RevisionRequired -> Submitted).
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>Submitter: Redirect to Details
```

### 7.8 Override Return-By Date

```mermaid
sequenceDiagram
    actor PM as ProjectManager
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    PM->>Ctrl: POST /submittals/{id}/override-return-by
    Ctrl->>Svc: OverrideReturnByDateAsync(id, newDate, reason)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>Svc: Validate status ∈ {Submitted, UnderReview}
    Svc->>Svc: submittal.OverrideReturnByDate(...)
    Note over Svc: Revision.OverrideReturnByDate\ncreates ReturnByOverride audit record.\nRevision.ReturnByDate updated.
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>PM: Redirect to Details
```

### 7.9 Withdraw (from Draft)

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/withdraw
    Ctrl->>Svc: WithdrawAsync(id, reason)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>Svc: submittal.Withdraw(reason, ...)
    Note over Svc: StatusTransition appended (Draft -> Withdrawn, with reason).\nClosedAt set.
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>Submitter: Redirect to Details
```

### 7.10 Abandon (from RevisionRequired)

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/abandon
    Ctrl->>Svc: AbandonAsync(id, reason)
    Svc->>Repo: GetByIdAsync(id)
    Repo-->>Svc: submittal graph
    Svc->>Svc: submittal.Abandon(reason, ...)
    Note over Svc: StatusTransition appended (RevisionRequired -> Abandoned).\nClosedAt set.
    Svc->>UoW: SaveChangesAsync()
    Svc-->>Ctrl: committed
    Ctrl-->>Submitter: Redirect to Details
```

### 7.11 Add Document

```mermaid
sequenceDiagram
    actor Submitter
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant FS as IFileStorageService
    participant Repo as ISubmittalRepository
    participant UoW as IUnitOfWork

    Submitter->>Ctrl: POST /submittals/{id}/documents (file)
    Ctrl->>Svc: AddDocumentAsync(id, fileStream, fileName, contentType)
    Svc->>Svc: Validate content-type allowlist\nsize ≤ 100 MB\nmagic-byte signature
    alt validation fails
        Svc-->>Ctrl: DomainException
        Ctrl-->>Submitter: 400 with message
    else
        Svc->>Repo: GetByIdAsync(id)
        Repo-->>Svc: submittal graph
        Svc->>Svc: Validate status == Draft
        Svc->>FS: SaveAsync(stream, fileName, contentType)
        FS-->>Svc: FileReference
        Svc->>Svc: submittal.AddDocument(fileReference)
        Svc->>UoW: SaveChangesAsync()
        alt database commit fails
            Note over Svc,FS: File is orphaned on disk.\nDatabase has no dangling reference.\nCleanup deferred (out of v1).
            Svc-->>Ctrl: Exception
        else
            Svc-->>Ctrl: committed
            Ctrl-->>Submitter: Redirect to Details
        end
    end
```

### 7.12 Download Document

```mermaid
sequenceDiagram
    actor User
    participant Ctrl as SubmittalsController
    participant Svc as SubmittalsService
    participant ProjQ as IProjectQueryService
    participant FS as IFileStorageService

    User->>Ctrl: GET /submittals/{id}/documents/{docId}
    Ctrl->>Svc: GetDocumentReferenceAsync(id, docId, currentUserId)
    Svc->>ProjQ: IsMember(projectId, currentUserId)
    ProjQ-->>Svc: true
    Svc->>Svc: Validate document exists on a revision
    Svc-->>Ctrl: FileReference
    Ctrl->>FS: GetMetadataAsync(fileId)
    FS-->>Ctrl: FileMetadataDto (FileName, ContentType)
    Ctrl->>FS: OpenReadAsync(fileId)
    FS-->>Ctrl: Stream
    Ctrl-->>User: FileStreamResult\n(content-type, original filename)
```

---

## 8. Authorization Flows

### 8.1 Authorization Decision Flow

```mermaid
flowchart TD
    A[Request arrives] --> B{Authenticated?}
    B -->|No| R1[302 Redirect to Login]
    B -->|Yes| C{Role matches policy?}
    C -->|No| R2[403 Forbidden]
    C -->|Yes| D{ProjectMember or SystemAdmin?}
    D -->|No| R2
    D -->|Yes| E{Resource-level check required?}
    E -->|No| OK[Proceed]
    E -->|Yes| F{Assigned reviewer or valid actor?}
    F -->|No| R2
    F -->|Yes| OK
```

### 8.2 Reviewer Validation on Assignment

```mermaid
flowchart TD
    A[AssignReviewer requested] --> B{User exists?}
    B -->|No| F1[NotFoundException]
    B -->|Yes| C{Role == TechnicalReviewer?}
    C -->|No| F2[DomainException]
    C -->|Yes| D{Is project member?}
    D -->|No| F2
    D -->|Yes| E{Submittal status == Submitted?}
    E -->|No| F3[InvalidStateTransitionException]
    E -->|Yes| OK[Create Review\nStatus -> UnderReview]
```

---

## 9. Audit Trail Flows

The domain creates audit records inside the operation that triggers them, per ADR-0011. The following diagrams show which operations append which audit records.

### 9.1 StatusTransition — Triggered on Every State Change

```mermaid
flowchart LR
    subgraph DOMAIN_METHOD["Domain method that changes state"]
        M1["Submittal.SubmitRevision"]
        M2["Submittal.AssignReviewer"]
        M3["Submittal.RecordDecision"]
        M4["Submittal.Acknowledge"]
        M5["Submittal.Withdraw"]
        M6["Submittal.Abandon"]
    end

    subgraph AUDIT["Audit record appended atomically"]
        A[StatusTransition\nFromStatus\nToStatus\nChangedByUserId\nChangedAt\nReason]
    end

    M1 --> A
    M2 --> A
    M3 --> A
    M4 --> A
    M5 --> A
    M6 --> A
```

### 9.2 ReturnByOverride — Triggered on Override

```mermaid
flowchart LR
    M["Submittal.OverrideReturnByDate\n(delegates to Revision.OverrideReturnByDate)"] --> A[ReturnByOverride\nPriorReturnByDate\nNewReturnByDate\nReason\nOverriddenByUserId\nOverriddenAt]
    M --> U[Revision.ReturnByDate updated]
```

### 9.3 ReviewReassignment — Triggered on Reassign

```mermaid
flowchart LR
    M["Review.Reassign\n(via Submittal.ReassignReviewer)"] --> A[ReviewReassignment\nPriorReviewerUserId\nNewReviewerUserId\nReassignedByUserId\nReassignedAt\nReason]
    M --> U[Review.ReviewerUserId updated]
    M --> G{Review.Decision null?}
    G -->|No| X[Rejected -> InvalidStateTransitionException]
```

---

## 10. Blocked Actions and Upstream Responsibility

### 10.1 What "Blocked" Means

A blocked action is a use case that a role is authorized to invoke but cannot complete because an upstream dependency is unsatisfied. Blocking is a design feature, not a defect — it enforces the dependency graph and prevents orphaned or invalid data.

Two kinds of blocking exist:

- **Structural blocking.** The action cannot complete because a required entity does not exist. Examples: a Submitter attempting to create a submittal when the project has no spec sections selected; a PM attempting to assign a reviewer who is not a project member. These are enforced by CROSS-xxx rules at the application layer (see Domain Model §6.1).

- **State blocking.** The action cannot complete because the target entity is in the wrong state. Examples: a reviewer attempting to reassign after a decision has been recorded; a submitter attempting to add a document to a submitted revision. These are enforced by entity guards (see Domain Model §6.3).

Both kinds of blocking produce a domain or application exception mapped to an HTTP 4xx response per Application Design §4.2.4.

### 10.2 Dependency Failure Points

The following table lists the most common dependency failure points in practice, along with the correct interpretation and the correct resolution.

| Symptom | Interpretation | Resolution |
|---|---|---|
| Submitter cannot create submittal: *"No spec section selected"* | Project setup is incomplete. | Project Manager must call `SelectSpecSection` on the project. |
| Submitter cannot create submittal: *"Not a project member"* | Provisioning happened but membership did not. | Project Manager must call `AddMember` for this user and project. |
| Submitter cannot create submittal: *"No responsible company"* | Cold start is incomplete. | System Administrator must register at least one ResponsibleCompany. |
| Project Manager cannot select spec section: empty dropdown | Spec section catalog is empty. | System Administrator must populate catalog entries (TR-FR-023). |
| Project Manager cannot assign reviewer: *"Reviewer is not a project member"* | Reviewer's account exists but project membership does not. | Project Manager must add the reviewer as a project member first. |
| Project Manager cannot assign reviewer: *"Reviewer role is not TechnicalReviewer"* | Wrong role was assigned during provisioning. | System Administrator must deactivate the account and provision a new account with the correct role (role is immutable per INV-U-002). |
| Technical Reviewer cannot record decision: *"Not the assigned reviewer"* | Assignment happened but for a different reviewer, or no assignment exists. | Project Manager must confirm assignment (TR-FR-040). |
| Technical Reviewer cannot record decision: *"Status is not UnderReview"* | Reviewer is attempting to act on a revision that has not been assigned to anyone yet. | Project Manager must assign first (T3 transition in Domain Model §6.4). |

The pattern across all these: **the user experiencing the block is not the user who must resolve it.** Every block points upstream to a role with a specific corrective action.

### 10.3 How the System Should Communicate Blockage

Per Application Design §4.2.4 and VE-04, blocked actions surface to the user as clear error messages. This document adds a presentation-layer recommendation:

> Error messages for blocked actions should name the upstream role whose action is missing. *"Spec section must be selected for this project before creating a submittal"* is more useful than *"Invalid project state"* — the first tells the Submitter to contact the Project Manager; the second tells them nothing.

This is a presentation-layer responsibility, not a domain-layer one. The domain exceptions should be precise (per Domain Design DE-03), but the presentation layer should translate them into messages that identify the responsible role when that role is not the current user.

---

## 11. Ball-in-Court as a Dependency Expression

### 11.1 Every Status Has a Responsible Role

The ball-in-court concept from Business Model §8.4 is a status-level expression of the same role dependency model. Each non-terminal status identifies exactly one role whose action is required to advance the submittal.

| Submittal Status | Ball in Court | The Role Must Act On |
|---|---|---|
| Draft | Submitter | Submission (T1 transition) |
| Submitted | Project Manager | Reviewer assignment (T3 transition) |
| UnderReview | Technical Reviewer | Decision recording (T4–T7 transitions) |
| AwaitingAcknowledgement | Submitter | Acknowledgement (T8 transition) |
| RevisionRequired | Submitter | Revision creation and submission (T9 transition) |

Terminal statuses (Approved, Closed, Rejected, Withdrawn, Abandoned) have no ball-in-court role — no action from any role can advance them.

The pattern holds because the state machine (Domain Model §6.4) is designed so that each non-terminal status has a single-role outgoing transition. A submittal cannot be simultaneously waiting on two roles. The state machine is the encoding of the role dependency structure at the submittal level.

### 11.2 The Dependency Chain in a Live Submittal

Consider a single submittal across its lifecycle. The following table shows the dependency chain at each step.

| Step | Status | Responsible Role | Preceding Dependency |
|---|---|---|---|
| 1 | Draft | Submitter | Submittal has been created (project, spec section, company all exist). |
| 2 | Submitted | Project Manager | Submitter has submitted; revision has at least one document. |
| 3 | UnderReview | Technical Reviewer | PM has assigned a reviewer who is a project member with the TechnicalReviewer role. |
| 4 | AwaitingAcknowledgement | Submitter | Reviewer has recorded an ApprovedAsNoted decision. |
| 5 | Closed | *(none)* | Submitter has acknowledged; the submittal is terminal. |

For a ReviseAndResubmit path, the chain cycles:

| Step | Status | Responsible Role | Preceding Dependency |
|---|---|---|---|
| 3b | RevisionRequired | Submitter | Reviewer has recorded a ReviseAndResubmit decision. |
| 4b | Submitted | Project Manager | Submitter has created revision N+1 with at least one document. |
| 5b | UnderReview | Technical Reviewer | PM has confirmed reviewer assignment for revision N+1 (TR-FR-040). |

The pattern repeats identically for each revision. No revision bypasses any role. No role can act out of sequence — the state machine enforces this via `InvalidStateTransitionException` at each step.

This is why the ball-in-court model is stable: it does not describe a preference about who should act; it describes the dependency structure. The submittal cannot progress without each role acting in turn.

---

## 12. Terminal States

```mermaid
flowchart TD
    A[Any state] --> B{Terminal?}
    B -->|Approved| T1[Terminal — no outgoing transitions]
    B -->|Closed| T2[Terminal — no outgoing transitions]
    B -->|Rejected| T3[Terminal — no outgoing transitions]
    B -->|Withdrawn| T4[Terminal — no outgoing transitions]
    B -->|Abandoned| T5[Terminal — no outgoing transitions]
    T1 --> X[Any transition attempt -> InvalidStateTransitionException]
    T2 --> X
    T3 --> X
    T4 --> X
    T5 --> X
```

---

## 13. Anti-Patterns and Common Failures

### 13.1 Skipped Dependency Steps

A skipped dependency step produces a partial setup that appears functional until the specific blocked action is attempted.

Common examples:

- Provisioning a Submitter account but not adding the Submitter to any project. The account works, login succeeds, but the Submitter has nothing to do — every project is invisible because they are not a member of any.
- Creating a project but not selecting spec sections. The project exists, is active, and shows up in lists — but submittal creation fails because spec section selection is a hard precondition (RC-002).
- Assigning a reviewer before the revision is submitted. The state machine rejects this (T3 requires Status == Submitted) — the failure surfaces at the PM's action, not at the reviewer's, which is the correct behavior.
- Attempting to acknowledge before the reviewer has recorded an ApprovedAsNoted decision. The state machine rejects this (T8 requires Status == AwaitingAcknowledgement).

The correct discipline: treat project setup, user onboarding, and submittal setup as multi-step operations with explicit "setup complete" criteria (see [§5.2.1](#521-new-project-setup), [§5.2.2](#522-new-user-onboarding)). A setup in progress is not a setup that failed — it is a setup that has not yet unblocked the next role.

### 13.2 Orphaned Dependencies

An orphaned dependency is an entity that exists but cannot be used because a required relationship is missing.

- A ResponsibleCompany exists but no project uses it — this is fine, it is reference data waiting to be referenced.
- A Project exists but has no members — this is not fine, it is a project that no one except the PM can act on. It should be treated as an incomplete setup.
- A Submittal exists in Draft but has never had a document attached — this is fine for the initial draft, but blocks submission (STATE-008).

The system does not prevent orphaned dependencies at creation time — creating a company before any project needs it is correct; creating a project before any members are added is a valid intermediate state. The system does prevent acting on an entity whose dependency is missing.

### 13.3 Role Collision Attempts

Per TR-FR-003, each user holds exactly one role. This creates operational friction when a person combines two roles in practice — for example, a Project Manager who also serves as Technical Reviewer on certain submittals. The Business Model (§13.1 assumption 14) records this as a known limitation.

The correct handling of role collisions:

- A person who combines roles must have two separate accounts, one per role.
- Each account is added to project membership independently (the PM account and the Reviewer account are separate members). Note: only the Project Manager adds members — if the same person operates both accounts, they still use the PM account to add the Reviewer account.
- Reviewer assignment (TR-FR-041) requires the reviewer account, not the PM account — even if the same person operates both.

Attempting to bypass this — for example, by assigning the PM's account as a reviewer — fails at the role check (TR-FR-041). The correct path is deactivation-and-reprovision (per RT-05 in Security Design) or, for a future version, extending the role model to support combined roles.

This is not a failure of the dependency model — it is an intentional simplification documented in the Business Model. The workflow reflects it by treating each role as a distinct actor.

---

## 14. Notes on Scenarios Not Shown

Three scenarios are deliberately absent from the diagram set because they are governed by decisions captured elsewhere:

- **Concurrent state changes** — the `ROWVERSION`-based optimistic concurrency mechanism (Data Model EX-06, Infrastructure Design §6) is a persistence-level concern, not a domain scenario. Its behavior on conflict is: `SaveChangesAsync` throws, the transaction rolls back, and the Application layer surfaces a `ConcurrencyConflictException`.

- **Status derivation as a runtime invariant** — the "Status always equals the derived status of the current revision" invariant (Domain Model INV-S-007) is enforced by the domain's own structure: every state-changing method transitions both fields atomically. The derivation diagram ([§4.5](#45-submittal-status-derivation)) is the specification; the sequence diagrams (§7.5–§7.10) are the implementations.

- **Cross-module transactions** — the atomicity of use cases spanning multiple modules (e.g., submittal creation reading Projects, SpecSections, Companies) is a persistence concern (ADR-0003, Infrastructure Design §10.7.3), not a domain state flow. The sequence diagrams show the reads; the transaction boundary is invisible at the domain level.

---

## 15. Conclusion

Submittal Tracker's operational model is strictly acyclic and strictly ordered at the role level, and fully specified at the technical level. The role dependency model and the technical workflow model describe the same system from two complementary perspectives: the role model describes who must act when, and the technical model describes how the system behaves at each step.

The **role dependency structure** — described in [§2](#2-role-dependency-model), activated in [§5](#5-activation-sequences), gated in [§6](#6-role-activation-gates) — establishes that the System Administrator gates all other roles, the Project Manager gates the Submitter's productive work and the Technical Reviewer's decision recording, and the Submitter and Technical Reviewer collaborate but do not depend on each other directly. The cold-start sequence establishes the minimum viable system state. The steady-state sequences establish how new projects, users, and submittals are activated repeatedly. The blocked-action semantics establish how dependencies are enforced and communicated.

The **technical workflow structure** — described in [§3](#3-structural-views), detailed in [§4](#4-state-machines), [§7](#7-use-case-sequence-diagrams), [§8](#8-authorization-flows), and [§9](#9-audit-trail-flows) — establishes that the domain applies aggregate-root discipline (Submittal and Project are aggregate roots, each the sole entry point for its owned graph), that the state machines enforce role ordering through guard clauses, that audit records are created inside domain methods per ADR-0011, and that authorization is enforced at three levels (controller policy, custom handler, application service).

Three principles summarize the role dependency model:

1. **Dependencies are directional and acyclic.** The System Administrator can act on an empty system; no other role can. Every role depends on at least one upstream role. No role depends on a downstream role.

2. **Blocked actions point upstream.** When a role cannot act, the corrective action belongs to the role that owns the missing dependency. The system should express blockages in terms that identify the upstream role.

3. **Setup is multi-step.** Project setup, user onboarding, and submittal setup are not single actions — each crosses role boundaries. Treating any of them as a single step produces incomplete setups that appear functional but fail at the first downstream action.

The role dependency model is the structural foundation on which the submittal lifecycle described in Business Model §8 rests. Business operations become possible only when every upstream dependency has been satisfied — and remain possible only as long as each role continues to act on its turn in the ball-in-court cycle. The technical workflow model is the mechanism that enforces this structure at the state-machine, aggregate, and persistence layers.

Together, the two views describe a system whose role ordering is enforced structurally, not by convention — every blocked action, every illegal transition, every unauthorized operation fails at a specific layer with a specific error, and the ball-in-court model gives every state a single owner.

---

**End of document.**
