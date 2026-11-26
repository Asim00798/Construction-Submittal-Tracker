# Construction Submittal Tracker
## Data Model Diagrams

**Source:** Data Model Document v1.1

---

## Contents

1. Full Entity Relationship Diagram
2. Diagram Legend
3. Module View A — Identity, Catalog, and Project Setup
4. Module View B — Submittal Core
5. Module View C — Review, Acknowledgement, and Overrides
6. Relationship Summary
7. Cascade Behavior Summary

---

## 1. Full Entity Relationship Diagram

This diagram shows all 15 tables (including `AspNetUsers`), their primary and foreign keys, and every foreign-key relationship from §4.1 of the Data Model Document. Only key columns and a representative set of business columns are shown. The full column list is in §3.2 of the Data Model Document.

```mermaid
erDiagram
    AspNetUsers ||--|| Users : "1:1 same Id"

    Users ||--o{ Projects : "CreatedBy"
    Users ||--o{ ProjectSpecSections : "SelectedBy"
    Users ||--o{ ProjectMemberships : "AddedBy / member"
    Users ||--o{ Submittals : "CreatedBy"
    Users ||--o{ Revisions : "SubmittedBy"
    Users ||--o{ SubmittalDocuments : "UploadedBy"
    Users ||--o{ Reviews : "Reviewer / AssignedBy"
    Users ||--o{ ReviewReassignments : "Prior / New / ReassignedBy"
    Users ||--o{ Acknowledgements : "AcknowledgedBy"
    Users ||--o{ ReturnByOverrides : "OverriddenBy"
    Users ||--o{ StatusTransitions : "ChangedBy"

    Projects ||--o{ ProjectSpecSections : "has"
    Projects ||--o{ ProjectMemberships : "has"
    Projects ||--o{ Submittals : "contains"

    SpecSections ||--o{ ProjectSpecSections : "selected in"
    SpecSections ||--o{ Submittals : "classifies"

    ResponsibleCompanies ||--o{ Submittals : "responsible for"

    Submittals ||--|{ Revisions : "owns"
    Submittals |o--o| Revisions : "CurrentRevisionId (circular)"
    Submittals ||--o{ StatusTransitions : "history"

    Revisions |o--o{ StatusTransitions : "revision-scoped (optional)"
    Revisions ||--o{ SubmittalDocuments : "contains"
    Revisions |o--o| Reviews : "reviewed by"
    Revisions |o--o| Acknowledgements : "acknowledged by"
    Revisions ||--o{ ReturnByOverrides : "overridden"

    Reviews ||--o{ ReviewReassignments : "reassigned"

    AspNetUsers {
        UNIQUEIDENTIFIER Id PK "Matches Users.UserId"
        nvarchar UserName
        nvarchar Email
        nvarchar PasswordHash
    }

    Users {
        UNIQUEIDENTIFIER UserId PK "Matches AspNetUsers.Id"
        nvarchar Email UK
        nvarchar DisplayName
        nvarchar Role "Submitter, ProjectManager, TechnicalReviewer, SystemAdministrator"
        nvarchar Status "Active, Deactivated"
        datetimeoffset DeactivatedAt
    }

    Projects {
        UNIQUEIDENTIFIER ProjectId PK
        nvarchar Number UK
        nvarchar Name
        int DefaultReviewPeriodDays
        nvarchar Status "Active, Archived"
        UNIQUEIDENTIFIER CreatedByUserId FK
        rowversion RowVersion
    }

    SpecSections {
        UNIQUEIDENTIFIER SpecSectionId PK
        nvarchar Code UK "XX XX XX"
        nvarchar Title
        nvarchar Status "Active, Archived"
        rowversion RowVersion
    }

    ResponsibleCompanies {
        UNIQUEIDENTIFIER CompanyId PK
        nvarchar Name
        nvarchar Type "GeneralContractor, Subcontractor, Supplier, Consultant, Other"
        nvarchar Status "Active, Archived"
        rowversion RowVersion
    }

    ProjectSpecSections {
        UNIQUEIDENTIFIER ProjectId PK, FK
        UNIQUEIDENTIFIER SpecSectionId PK, FK
        datetimeoffset SelectedAt
        UNIQUEIDENTIFIER SelectedByUserId FK
    }

    ProjectMemberships {
        UNIQUEIDENTIFIER ProjectId PK, FK
        UNIQUEIDENTIFIER UserId PK, FK
        datetimeoffset AddedAt
        UNIQUEIDENTIFIER AddedByUserId FK
    }

    Submittals {
        UNIQUEIDENTIFIER SubmittalId PK
        UNIQUEIDENTIFIER ProjectId FK
        UNIQUEIDENTIFIER SpecSectionId FK
        UNIQUEIDENTIFIER ResponsibleCompanyId FK
        nvarchar NumberSpecSectionCode "Immutable snapshot"
        int NumberSequence "Immutable"
        nvarchar Title
        nvarchar Type "ShopDrawing, ProductData, Sample, Mockup, OAndM, Warranty, Certification"
        nvarchar Status "Draft through Abandoned (10 values)"
        UNIQUEIDENTIFIER CurrentRevisionId FK "Nullable during creation"
        datetimeoffset ClosedAt
        UNIQUEIDENTIFIER CreatedByUserId FK
        rowversion RowVersion
    }

    Revisions {
        UNIQUEIDENTIFIER RevisionId PK
        UNIQUEIDENTIFIER SubmittalId FK
        int RevisionNumber
        datetimeoffset SubmittedAt
        UNIQUEIDENTIFIER SubmittedByUserId FK
        date ReturnByDate
        date PlannedReturnByDate
        rowversion RowVersion
    }

    SubmittalDocuments {
        UNIQUEIDENTIFIER DocumentId PK
        UNIQUEIDENTIFIER RevisionId FK
        nvarchar FileName
        nvarchar ContentType
        bigint SizeBytes
        nvarchar StoragePath
        datetimeoffset UploadedAt
        UNIQUEIDENTIFIER UploadedByUserId FK
    }

    Reviews {
        UNIQUEIDENTIFIER ReviewId PK
        UNIQUEIDENTIFIER RevisionId FK, UK
        UNIQUEIDENTIFIER ReviewerUserId FK
        UNIQUEIDENTIFIER AssignedByUserId FK
        datetimeoffset AssignedAt
        nvarchar Decision "Approved, ApprovedAsNoted, ReviseAndResubmit, Rejected"
        nvarchar Comments
        datetimeoffset DecidedAt
        rowversion RowVersion
    }

    ReviewReassignments {
        UNIQUEIDENTIFIER ReassignmentId PK
        UNIQUEIDENTIFIER ReviewId FK
        UNIQUEIDENTIFIER PriorReviewerUserId FK
        UNIQUEIDENTIFIER NewReviewerUserId FK
        UNIQUEIDENTIFIER ReassignedByUserId FK
        datetimeoffset ReassignedAt
        nvarchar Reason
    }

    Acknowledgements {
        UNIQUEIDENTIFIER AcknowledgementId PK
        UNIQUEIDENTIFIER RevisionId FK, UK
        UNIQUEIDENTIFIER AcknowledgedByUserId FK
        datetimeoffset AcknowledgedAt
        nvarchar Comments
    }

    ReturnByOverrides {
        UNIQUEIDENTIFIER OverrideId PK
        UNIQUEIDENTIFIER RevisionId FK
        date PriorReturnByDate
        date NewReturnByDate
        nvarchar Reason
        UNIQUEIDENTIFIER OverriddenByUserId FK
        datetimeoffset OverriddenAt
    }

    StatusTransitions {
        UNIQUEIDENTIFIER TransitionId PK
        UNIQUEIDENTIFIER SubmittalId FK
        UNIQUEIDENTIFIER RevisionId FK "Nullable"
        nvarchar FromStatus
        nvarchar ToStatus
        UNIQUEIDENTIFIER ChangedByUserId FK
        datetimeoffset ChangedAt
        nvarchar Reason "Required for Withdrawn or Abandoned"
    }
```

---

## 2. Diagram Legend

### Crow's foot cardinality symbols

| Symbol (left side) | Meaning |
|---|---|
| `\|\|` | Exactly one |
| `\|o` | Zero or one |
| `}o` | Zero or many |
| `}\|` | One or many |

| Relationship | Reads as |
|---|---|
| `Projects \|\|--o{ Submittals` | One project has zero or more submittals |
| `Submittals \|\|--\|{ Revisions` | One submittal has one or more revisions |
| `Revisions \|o--o\| Reviews` | One revision has zero or one review |

### Attribute key markers

| Marker | Meaning |
|---|---|
| `PK` | Primary key (single or part of a composite key) |
| `FK` | Foreign key |
| `UK` | Unique constraint |

### Other conventions

- **Nullable columns** are not marked in the diagrams. Refer to §3.2 of the Data Model Document.
- **Enumerated values** are shown in the column comment strings where the set is short. Full check constraints are in §5.2.
- **Circular relationship:** `Submittals.CurrentRevisionId` and `Revisions.SubmittalId` form a loop (see EX-01 in §7.4 of the Data Model Document). The diagram shows both directions.
- **Dual-role users:** `Users` is referenced from many tables under different role names. Each edge label names the role.

---

## 3. Module View A — Identity, Catalog, and Project Setup

Shows the identity link, the reference catalogs, and project membership and spec-section selection.

```mermaid
erDiagram
    AspNetUsers ||--|| Users : "1:1 same Id"

    Users ||--o{ Projects : "CreatedBy"
    Users ||--o{ ProjectSpecSections : "SelectedBy"
    Users ||--o{ ProjectMemberships : "member / AddedBy"

    Projects ||--o{ ProjectSpecSections : "has"
    Projects ||--o{ ProjectMemberships : "has"

    SpecSections ||--o{ ProjectSpecSections : "selected in"

    AspNetUsers {
        UNIQUEIDENTIFIER Id PK
        nvarchar UserName
        nvarchar PasswordHash
    }

    Users {
        UNIQUEIDENTIFIER UserId PK
        nvarchar Email UK
        nvarchar DisplayName
        nvarchar Role
        nvarchar Status
    }

    Projects {
        UNIQUEIDENTIFIER ProjectId PK
        nvarchar Number UK
        nvarchar Name
        int DefaultReviewPeriodDays
        nvarchar Status
    }

    SpecSections {
        UNIQUEIDENTIFIER SpecSectionId PK
        nvarchar Code UK
        nvarchar Title
        nvarchar Status
    }

    ProjectSpecSections {
        UNIQUEIDENTIFIER ProjectId PK, FK
        UNIQUEIDENTIFIER SpecSectionId PK, FK
        datetimeoffset SelectedAt
    }

    ProjectMemberships {
        UNIQUEIDENTIFIER ProjectId PK, FK
        UNIQUEIDENTIFIER UserId PK, FK
        datetimeoffset AddedAt
    }
```

---

## 4. Module View B — Submittal Core

Shows the submittal, its revisions, uploaded documents, and the status history. The reference data it depends on (projects, spec sections, companies, users) is included.

```mermaid
erDiagram
    Users ||--o{ Submittals : "CreatedBy"
    Users ||--o{ Revisions : "SubmittedBy"
    Users ||--o{ SubmittalDocuments : "UploadedBy"
    Users ||--o{ StatusTransitions : "ChangedBy"

    Projects ||--o{ Submittals : "contains"
    SpecSections ||--o{ Submittals : "classifies"
    ResponsibleCompanies ||--o{ Submittals : "responsible for"

    Submittals ||--|{ Revisions : "owns"
    Submittals |o--o| Revisions : "CurrentRevisionId (circular)"
    Submittals ||--o{ StatusTransitions : "history"

    Revisions |o--o{ StatusTransitions : "revision-scoped (optional)"
    Revisions ||--o{ SubmittalDocuments : "contains"

    Projects {
        UNIQUEIDENTIFIER ProjectId PK
        nvarchar Number UK
        nvarchar Name
    }

    SpecSections {
        UNIQUEIDENTIFIER SpecSectionId PK
        nvarchar Code UK
        nvarchar Title
    }

    ResponsibleCompanies {
        UNIQUEIDENTIFIER CompanyId PK
        nvarchar Name
        nvarchar Type
    }

    Users {
        UNIQUEIDENTIFIER UserId PK
        nvarchar DisplayName
    }

    Submittals {
        UNIQUEIDENTIFIER SubmittalId PK
        UNIQUEIDENTIFIER ProjectId FK
        UNIQUEIDENTIFIER SpecSectionId FK
        UNIQUEIDENTIFIER ResponsibleCompanyId FK
        nvarchar NumberSpecSectionCode UK
        int NumberSequence UK
        nvarchar Title
        nvarchar Type
        nvarchar Status
        UNIQUEIDENTIFIER CurrentRevisionId FK
        datetimeoffset ClosedAt
        UNIQUEIDENTIFIER CreatedByUserId FK
    }

    Revisions {
        UNIQUEIDENTIFIER RevisionId PK
        UNIQUEIDENTIFIER SubmittalId FK, UK
        int RevisionNumber UK
        datetimeoffset SubmittedAt
        UNIQUEIDENTIFIER SubmittedByUserId FK
        date ReturnByDate
        date PlannedReturnByDate
    }

    SubmittalDocuments {
        UNIQUEIDENTIFIER DocumentId PK
        UNIQUEIDENTIFIER RevisionId FK
        nvarchar FileName
        nvarchar ContentType
        bigint SizeBytes
        nvarchar StoragePath
        nvarchar FileDescription
        datetimeoffset UploadedAt
    }

    StatusTransitions {
        UNIQUEIDENTIFIER TransitionId PK
        UNIQUEIDENTIFIER SubmittalId FK
        UNIQUEIDENTIFIER RevisionId FK
        nvarchar FromStatus
        nvarchar ToStatus
        UNIQUEIDENTIFIER ChangedByUserId FK
        datetimeoffset ChangedAt
        nvarchar Reason
    }
```

---

## 5. Module View C — Review, Acknowledgement, and Overrides

Shows what happens to a revision after submission: review assignment and decision, reviewer reassignment history, acknowledgement, and return-by date overrides.

```mermaid
erDiagram
    Users ||--o{ Reviews : "Reviewer / AssignedBy"
    Users ||--o{ ReviewReassignments : "Prior / New / ReassignedBy"
    Users ||--o{ Acknowledgements : "AcknowledgedBy"
    Users ||--o{ ReturnByOverrides : "OverriddenBy"

    Revisions |o--o| Reviews : "one review max"
    Revisions |o--o| Acknowledgements : "one acknowledgement max"
    Revisions ||--o{ ReturnByOverrides : "overridden"

    Reviews ||--o{ ReviewReassignments : "reassigned"

    Users {
        UNIQUEIDENTIFIER UserId PK
        nvarchar DisplayName
        nvarchar Role
    }

    Revisions {
        UNIQUEIDENTIFIER RevisionId PK
        UNIQUEIDENTIFIER SubmittalId FK
        int RevisionNumber
        datetimeoffset SubmittedAt
        date ReturnByDate
    }

    Reviews {
        UNIQUEIDENTIFIER ReviewId PK
        UNIQUEIDENTIFIER RevisionId FK, UK
        UNIQUEIDENTIFIER ReviewerUserId FK
        UNIQUEIDENTIFIER AssignedByUserId FK
        datetimeoffset AssignedAt
        nvarchar Decision
        nvarchar Comments
        datetimeoffset DecidedAt
    }

    ReviewReassignments {
        UNIQUEIDENTIFIER ReassignmentId PK
        UNIQUEIDENTIFIER ReviewId FK
        UNIQUEIDENTIFIER PriorReviewerUserId FK
        UNIQUEIDENTIFIER NewReviewerUserId FK
        UNIQUEIDENTIFIER ReassignedByUserId FK
        datetimeoffset ReassignedAt
        nvarchar Reason
    }

    Acknowledgements {
        UNIQUEIDENTIFIER AcknowledgementId PK
        UNIQUEIDENTIFIER RevisionId FK, UK
        UNIQUEIDENTIFIER AcknowledgedByUserId FK
        datetimeoffset AcknowledgedAt
        nvarchar Comments
    }

    ReturnByOverrides {
        UNIQUEIDENTIFIER OverrideId PK
        UNIQUEIDENTIFIER RevisionId FK
        date PriorReturnByDate
        date NewReturnByDate
        nvarchar Reason
        UNIQUEIDENTIFIER OverriddenByUserId FK
        datetimeoffset OverriddenAt
    }
```

---

## 6. Relationship Summary

Counts are taken from §4.1 (foreign keys) and §4.2 (cardinality) of the Data Model Document.

| Parent | Child | Cardinality | Optionality |
|---|---|---|---|
| Projects | ProjectSpecSections | 1 to 0..* | Optional |
| Projects | ProjectMemberships | 1 to 0..* | Optional |
| Projects | Submittals | 1 to 0..* | Optional |
| SpecSections | ProjectSpecSections | 1 to 0..* | Optional |
| SpecSections | Submittals | 1 to 0..* | Optional |
| ResponsibleCompanies | Submittals | 1 to 0..* | Optional |
| Submittals | Revisions | 1 to 1..* | Required |
| Submittals | StatusTransitions | 1 to 1..* | Required once submitted |
| Revisions | SubmittalDocuments | 1 to 0..* | At least one before submission (application-enforced) |
| Revisions | Reviews | 1 to 0..1 | Optional, at most one |
| Revisions | Acknowledgements | 1 to 0..1 | Optional, at most one |
| Revisions | ReturnByOverrides | 1 to 0..* | Optional |
| Reviews | ReviewReassignments | 1 to 0..* | Optional |
| Users | (all audit and actor references) | 1 to 0..* | Optional |
| AspNetUsers | Users | 1 to 1 | Required (shared Id) |

---

## 7. Cascade Behavior Summary

Summarized from §4.4 of the Data Model Document.

| Parent deleted | Children affected | Behavior |
|---|---|---|
| Projects | ProjectSpecSections, ProjectMemberships | Cascade |
| Projects | Submittals | Blocked (NO ACTION) |
| Submittals | Revisions, StatusTransitions | Cascade |
| Revisions | SubmittalDocuments, Reviews, Acknowledgements, ReturnByOverrides | Cascade |
| Reviews | ReviewReassignments | Cascade |
| Revisions | StatusTransitions (RevisionId) | NO ACTION; transitions stay with the submittal |
| Users | All referencing tables | Blocked (NO ACTION); users are deactivated, never deleted |

---

*End of diagram document.*
