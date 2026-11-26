# Construction Submittal Tracker
## Data Model Document

| Document Information | Details |
|---|---|
| **Document Type** | Data Model |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.1 |
| **Status** | Initial Specification |
| **Aligned With** | Domain Model v1.1, TRD v1.3 |
| **Database** | Microsoft SQL Server |
| **Audience** | Development team, DBA, QA |

---

## Table of Contents

1. Document Overview
   - 1.1 Purpose
   - 1.2 Scope
   - 1.3 References
2. Data Model Overview
   - 2.1 Data Model Description
   - 2.2 Database Modeling Approach
   - 2.3 Database Technology
   - 2.4 Entity Relationship Diagram (ERD)
3. Database Tables
   - 3.1 Table Definitions
   - 3.2 Column Definitions
   - 3.3 Data Types
   - 3.4 Primary Keys
   - 3.5 Default Values
   - 3.6 Nullability
4. Database Relationships
   - 4.1 Foreign Keys
   - 4.2 Relationship Types and Cardinality
   - 4.3 Referential Integrity
   - 4.4 Delete and Update Behaviors
5. Database Constraints
   - 5.1 Unique Constraints
   - 5.2 Check Constraints
   - 5.3 Not Null Constraints
   - 5.4 Other Data Integrity Constraints
6. Indexing Strategy
   - 6.1 Index Definitions
   - 6.2 Unique Indexes
   - 6.3 Composite Indexes
   - 6.4 Indexing Considerations
7. Domain-to-Data Mapping
   - 7.1 Domain Entity-to-Table Mapping
   - 7.2 Value Object-to-Column Mapping
   - 7.3 Domain Relationship-to-Database Relationship Mapping
   - 7.4 Mapping Exceptions and Special Cases
8. Conclusion

---

## 1. Document Overview

### 1.1 Purpose

This document defines the logical data model of the Construction Submittal Tracker. It translates the domain model into a concrete, implementable SQL Server schema — tables, columns, data types, keys, foreign keys, constraints, and indexes.

It serves as the reference for:

- **Database implementation** — DDL script creation and EF Core migration authoring.
- **Data integrity** — which invariants are enforced at the database level.
- **Query performance** — index design for the application's query patterns.

### 1.2 Scope

**In scope:**

- All tables required to persist the domain entities and value objects.
- Primary keys, foreign keys, and referential integrity rules.
- Unique constraints, check constraints, and not-null constraints.
- Indexes and their rationale.
- Mapping of every domain concept to its physical representation.

**Out of scope:**

- Application-layer business logic (in the Domain Model).
- Query implementations, ORM mappings, repository interfaces (in the Technical Design).
- Deployment procedures, migration scripts (in Deployment & Operations).
- Reporting views, stored procedures, or ETL (not in v1 scope).

**Deployment assumption:** This data model assumes single-tenant deployment — one organization per installation, one database per tenant. There is no `TenantId` column on any table; the database itself is the tenant boundary. All "unique per tenant" business rules (UC-01, UC-02, UC-03) are therefore enforced as database-wide unique constraints. Multi-tenant operation would require adding a `TenantId` column to every table, re-keying every unique constraint, and re-scoping every foreign key; this is out of scope for v1.

### 1.3 References

| Reference | Purpose |
|---|---|
| Domain Model Document v1.1 | Primary source. Every entity, attribute, and relationship in this document traces to it. |
| Technical Requirements Document v1.3 | Data-level constraints (unique submittal numbers, concurrency handling, single role per user, etc.) |

Where this document appears to contradict the Domain Model Document v1.1, the Domain Model wins.

---

## 2. Data Model Overview

### 2.1 Data Model Description

The Submittal Tracker data model comprises 14 tables plus the ASP.NET Core Identity infrastructure tables. Its core is the **Submittal** — the entity around which revisions, reviews, acknowledgements, and audit records are organized.

The model is normalized to 3NF. Value objects are flattened to columns on their parent tables. Enumerations are stored as strings with check constraints. Every table that can be updated concurrently by multiple users carries a `RowVersion` for optimistic concurrency.

### 2.2 Database Modeling Approach

Relational, normalized, SQL Server–first. The model:

- Uses surrogate primary keys (`UNIQUEIDENTIFIER`) for all entities.
- Uses natural keys or composite keys only for join/association tables.
- Flattens value objects into columns on their parent entity.
- Persists enumerations as `NVARCHAR` with `CHECK` constraints.
- Applies optimistic concurrency via `ROWVERSION` columns on aggregate roots.
- Enforces invariants at the database level where possible (uniqueness, referential integrity, ranges, enumerations), leaving cross-entity rules to the application layer as documented in the Domain Model §2.2.

**Design choices:**

| Choice | Rationale |
|---|---|
| `UNIQUEIDENTIFIER` PKs (not `INT IDENTITY`) | Support distributed generation, migration between environments, and no surrogate key leakage across deployments |
| `NVARCHAR` for enumerations | Readability in queries and reports; small, stable value sets; easier evolution than integer codes |
| `DATETIMEOFFSET(7)` for timestamps | Preserves timezone information; supports audit and multi-region deployments |
| `DATE` for date-only values | Return-By dates, prior Return-By dates — semantically dates, not timestamps |
| `ROWVERSION` on mutable aggregate roots | Optimistic concurrency without locks; standard SQL Server pattern |
| No soft deletes | Terminal-status audit (`StatusTransition`) and append-only child records handle history; nothing should be soft-deleted |

### 2.3 Database Technology

| Element | Value |
|---|---|
| RDBMS | Microsoft SQL Server |
| Minimum version | SQL Server 2019 (for `DATETIMEOFFSET`, JSON functions if needed later) |
| Collation | `SQL_Latin1_General_CP1_CI_AS` (default; CI for text search, AS for compatibility) |
| Encryption at rest | Transparent Data Encryption (TDE) — recommended, deployment-level |
| Concurrency control | Optimistic (`ROWVERSION`); no application-level pessimistic locks in v1 |

### 2.4 Entity Relationship Diagram (ERD)

---

## 3. Database Tables

### 3.1 Table Definitions

| # | Table | Purpose | Row Volume Expectation |
|---|---|---|---|
| 1 | Projects | Construction projects in which submittals occur | 10s–100s per tenant |
| 2 | SpecSections | CSI specification catalog | 100s–1000s per tenant |
| 3 | ResponsibleCompanies | Organizations referenced by submittals | 100s–1000s per tenant |
| 4 | Users | Business users (extends AspNetUsers) | 10s–100s per tenant |
| 5 | AspNetUsers | ASP.NET Core Identity principal | Same as Users (1:1) |
| 6 | ProjectSpecSections | Project ↔ SpecSection associations | 10s–100s per project |
| 7 | ProjectMemberships | Project ↔ User associations | 5–50 per project |
| 8 | Submittals | Technical submissions | 100s–10,000s per project |
| 9 | Revisions | Versioned submissions | 1–3 avg per submittal |
| 10 | SubmittalDocuments | Uploaded files per revision | 1–5 avg per revision |
| 11 | Reviews | Evaluation of revisions | 0–1 per revision |
| 12 | Acknowledgements | Submit confirmation records | 0–1 per Approved-as-Noted revision |
| 13 | ReturnByOverrides | Return-By change audit | 0–2 avg per revision |
| 14 | StatusTransitions | Status change audit | 2–6 per submittal |
| 15 | ReviewReassignments | Reviewer reassignment audit | 0–3 avg per review |

*15 tables total, including AspNetUsers. This document describes tables 1–5, 6–15 in detail; AspNetUsers follows the standard ASP.NET Core Identity schema and is only extended where noted in §7.4.*

### 3.2 Column Definitions

#### Table: Projects

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| ProjectId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| Number | `NVARCHAR(50)` | No | — | Unique per tenant |
| Name | `NVARCHAR(200)` | No | — | — |
| DefaultReviewPeriodDays | `INT` | No | — | Must be ≥ 1 |
| Status | `NVARCHAR(20)` | No | `'Active'` | One of Active, Archived |
| CreatedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| CreatedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: SpecSections

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| SpecSectionId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| Code | `NVARCHAR(8)` | No | — | Format XX XX XX; unique per tenant |
| Title | `NVARCHAR(200)` | No | — | — |
| Status | `NVARCHAR(20)` | No | `'Active'` | One of Active, Archived |
| CreatedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: ResponsibleCompanies

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| CompanyId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| Name | `NVARCHAR(200)` | No | — | — |
| Type | `NVARCHAR(30)` | No | — | One of GeneralContractor, Subcontractor, Supplier, Consultant, Other |
| ContactName | `NVARCHAR(100)` | Yes | `NULL` | — |
| ContactEmail | `NVARCHAR(254)` | Yes | `NULL` | RFC-compliant if present |
| ContactPhone | `NVARCHAR(50)` | Yes | `NULL` | — |
| Notes | `NVARCHAR(1000)` | Yes | `NULL` | — |
| Status | `NVARCHAR(20)` | No | `'Active'` | One of Active, Archived |
| CreatedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: Users

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| UserId | `UNIQUEIDENTIFIER` | No | — | Primary key; matches AspNetUsers.Id |
| Email | `NVARCHAR(254)` | No | — | Unique per tenant; mirrored from AspNetUsers.Email |
| DisplayName | `NVARCHAR(100)` | No | — | — |
| Role | `NVARCHAR(30)` | No | — | One of Submitter, ProjectManager, TechnicalReviewer, SystemAdministrator |
| Status | `NVARCHAR(20)` | No | `'Active'` | One of Active, Deactivated |
| CreatedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| DeactivatedAt | `DATETIMEOFFSET(7)` | Yes | `NULL` | Non-null iff Status = 'Deactivated' |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: ProjectSpecSections

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| ProjectId | `UNIQUEIDENTIFIER` | No | — | Composite PK; FK to Projects |
| SpecSectionId | `UNIQUEIDENTIFIER` | No | — | Composite PK; FK to SpecSections |
| SelectedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| SelectedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |

#### Table: ProjectMemberships

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| ProjectId | `UNIQUEIDENTIFIER` | No | — | Composite PK; FK to Projects |
| UserId | `UNIQUEIDENTIFIER` | No | — | Composite PK; FK to Users |
| AddedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| AddedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |

#### Table: Submittals

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| SubmittalId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| ProjectId | `UNIQUEIDENTIFIER` | No | — | FK to Projects |
| SpecSectionId | `UNIQUEIDENTIFIER` | No | — | FK to SpecSections |
| ResponsibleCompanyId | `UNIQUEIDENTIFIER` | No | — | FK to ResponsibleCompanies |
| NumberSpecSectionCode | `NVARCHAR(8)` | No | — | Snapshot of SpecSection.Code at creation; immutable |
| NumberSequence | `INT` | No | — | Sequence within (Project, SpecSectionCode); immutable |
| Title | `NVARCHAR(200)` | No | — | — |
| Type | `NVARCHAR(30)` | No | — | One of SubmittalType values |
| Status | `NVARCHAR(30)` | No | `'Draft'` | One of SubmittalStatus values |
| CurrentRevisionId | `UNIQUEIDENTIFIER` | Yes | `NULL` | FK to Revisions; nullable only during the Submittal+Revision1 creation transaction — see §7.4 |
| CreatedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| CreatedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| ClosedAt | `DATETIMEOFFSET(7)` | Yes | `NULL` | Non-null iff Status is terminal |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: Revisions

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| RevisionId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| SubmittalId | `UNIQUEIDENTIFIER` | No | — | FK to Submittals |
| RevisionNumber | `INT` | No | — | Consecutive per submittal; unique per (SubmittalId, RevisionNumber) |
| SubmittedAt | `DATETIMEOFFSET(7)` | Yes | `NULL` | NULL iff Draft |
| SubmittedByUserId | `UNIQUEIDENTIFIER` | Yes | `NULL` | FK to Users; NULL iff Draft |
| ReturnByDate | `DATE` | Yes | `NULL` | Set on submission or by override |
| PlannedReturnByDate | `DATE` | Yes | `NULL` | Only non-null before submission |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: SubmittalDocuments

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| DocumentId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| RevisionId | `UNIQUEIDENTIFIER` | No | — | FK to Revisions |
| FileName | `NVARCHAR(255)` | No | — | Original filename |
| ContentType | `NVARCHAR(100)` | No | — | MIME type |
| SizeBytes | `BIGINT` | No | — | ≥ 0 |
| StoragePath | `NVARCHAR(500)` | No | — | Opaque storage key |
| FileDescription | `NVARCHAR(500)` | Yes | `NULL` | Optional |
| UploadedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| UploadedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |

#### Table: Reviews

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| ReviewId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| RevisionId | `UNIQUEIDENTIFIER` | No | — | FK to Revisions; unique (one review per revision) |
| ReviewerUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| AssignedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| AssignedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| Decision | `NVARCHAR(30)` | Yes | `NULL` | One of ReviewDecision values; NULL until decided |
| Comments | `NVARCHAR(4000)` | Yes | `NULL` | Required when Decision is ReviseAndResubmit or Rejected |
| DecidedAt | `DATETIMEOFFSET(7)` | Yes | `NULL` | Non-null iff Decision non-null |
| RowVersion | `ROWVERSION` | No | Auto | Optimistic concurrency |

#### Table: ReviewReassignments

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| ReassignmentId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| ReviewId | `UNIQUEIDENTIFIER` | No | — | FK to Reviews |
| PriorReviewerUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users; the reviewer being replaced |
| NewReviewerUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users; the replacement reviewer |
| ReassignedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users; who performed the reassignment |
| ReassignedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| Reason | `NVARCHAR(500)` | Yes | `NULL` | Optional |

#### Table: Acknowledgements

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| AcknowledgementId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| RevisionId | `UNIQUEIDENTIFIER` | No | — | FK to Revisions; unique (at most one per revision) |
| AcknowledgedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| AcknowledgedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| Comments | `NVARCHAR(2000)` | Yes | `NULL` | Optional |

#### Table: ReturnByOverrides

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| OverrideId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| RevisionId | `UNIQUEIDENTIFIER` | No | — | FK to Revisions |
| PriorReturnByDate | `DATE` | Yes | `NULL` | NULL if override set before prior date existed |
| NewReturnByDate | `DATE` | No | — | Must be ≥ revision submission date |
| Reason | `NVARCHAR(500)` | Yes | `NULL` | Optional |
| OverriddenByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| OverriddenAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |

#### Table: StatusTransitions

| Column | Data Type | Nullable | Default | Notes |
|---|---|---|---|---|
| TransitionId | `UNIQUEIDENTIFIER` | No | `NEWSEQUENTIALID()` | Primary key |
| SubmittalId | `UNIQUEIDENTIFIER` | No | — | FK to Submittals |
| RevisionId | `UNIQUEIDENTIFIER` | Yes | `NULL` | FK to Revisions; set when transition is revision-scoped |
| FromStatus | `NVARCHAR(30)` | No | — | One of SubmittalStatus values |
| ToStatus | `NVARCHAR(30)` | No | — | One of SubmittalStatus values; must differ from FromStatus |
| ChangedByUserId | `UNIQUEIDENTIFIER` | No | — | FK to Users |
| ChangedAt | `DATETIMEOFFSET(7)` | No | `SYSDATETIMEOFFSET()` | — |
| Reason | `NVARCHAR(500)` | Yes | `NULL` | Required when ToStatus is Withdrawn or Abandoned |

### 3.3 Data Types

| Type | Usage | Rationale |
|---|---|---|
| `UNIQUEIDENTIFIER` | All PKs and FKs | Distributed generation, no cross-environment collisions |
| `NVARCHAR(n)` | Text fields | Unicode support; size chosen to bound abuse |
| `INT` | Counters, sequences, review period days | Standard integer size |
| `BIGINT` | File size in bytes | Files can exceed 2 GB in theory; safe bound |
| `DATE` | Return-By dates | Semantic date (no time component) |
| `DATETIMEOFFSET(7)` | All timestamps | Preserves offset; audit-grade precision |
| `ROWVERSION` | Optimistic concurrency | SQL Server native |
| `BIT` | (not used in v1) | — |

### 3.4 Primary Keys

| Table | Primary Key |
|---|---|
| Projects | ProjectId |
| SpecSections | SpecSectionId |
| ResponsibleCompanies | CompanyId |
| Users | UserId |
| ProjectSpecSections | Composite (ProjectId, SpecSectionId) |
| ProjectMemberships | Composite (ProjectId, UserId) |
| Submittals | SubmittalId |
| Revisions | RevisionId |
| SubmittalDocuments | DocumentId |
| Reviews | ReviewId |
| ReviewReassignments | ReassignmentId |
| Acknowledgements | AcknowledgementId |
| ReturnByOverrides | OverrideId |
| StatusTransitions | TransitionId |

All primary keys are `UNIQUEIDENTIFIER` except the two association tables, which use composite keys.

### 3.5 Default Values

| Table | Column | Default |
|---|---|---|
| Projects | Status | `'Active'` |
| Projects | CreatedAt | `SYSDATETIMEOFFSET()` |
| SpecSections | Status | `'Active'` |
| SpecSections | CreatedAt | `SYSDATETIMEOFFSET()` |
| ResponsibleCompanies | Status | `'Active'` |
| ResponsibleCompanies | CreatedAt | `SYSDATETIMEOFFSET()` |
| Users | Status | `'Active'` |
| Users | CreatedAt | `SYSDATETIMEOFFSET()` |
| ProjectSpecSections | SelectedAt | `SYSDATETIMEOFFSET()` |
| ProjectMemberships | AddedAt | `SYSDATETIMEOFFSET()` |
| Submittals | Status | `'Draft'` |
| Submittals | CreatedAt | `SYSDATETIMEOFFSET()` |
| Reviews | AssignedAt | `SYSDATETIMEOFFSET()` |
| ReviewReassignments | ReassignedAt | `SYSDATETIMEOFFSET()` |
| Acknowledgements | AcknowledgedAt | `SYSDATETIMEOFFSET()` |
| ReturnByOverrides | OverriddenAt | `SYSDATETIMEOFFSET()` |
| StatusTransitions | ChangedAt | `SYSDATETIMEOFFSET()` |

All other columns have no default — they must be explicitly supplied.

### 3.6 Nullability

**Rule:** Columns are NOT NULL unless there is a documented reason for nullable.

**Nullable columns and their reason:**

| Table | Column | Reason |
|---|---|---|
| ResponsibleCompanies | ContactName, ContactEmail, ContactPhone, Notes | Optional contact metadata |
| Users | DeactivatedAt | Only set when deactivated |
| Submittals | CurrentRevisionId | Nullable only during creation transaction (see §7.4) |
| Submittals | ClosedAt | Set only when terminal |
| Revisions | SubmittedAt, SubmittedByUserId, ReturnByDate, PlannedReturnByDate | Draft revisions have no submission data |
| SubmittalDocuments | FileDescription | Optional |
| Reviews | Decision, Comments, DecidedAt | Null until decision recorded |
| ReviewReassignments | Reason | Optional |
| Acknowledgements | Comments | Optional |
| ReturnByOverrides | PriorReturnByDate, Reason | Prior date may not exist; reason optional |
| StatusTransitions | RevisionId, Reason | RevisionId set only for revision-scoped; Reason required only for withdrawal/abandonment |

---

## 4. Database Relationships

### 4.1 Foreign Keys

| # | Table | Column | References | On Delete | On Update |
|---|---|---|---|---|---|
| FK-01 | Projects | CreatedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-02 | ProjectSpecSections | ProjectId | Projects.ProjectId | CASCADE | NO ACTION |
| FK-03 | ProjectSpecSections | SpecSectionId | SpecSections.SpecSectionId | NO ACTION | NO ACTION |
| FK-04 | ProjectSpecSections | SelectedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-05 | ProjectMemberships | ProjectId | Projects.ProjectId | CASCADE | NO ACTION |
| FK-06 | ProjectMemberships | UserId | Users.UserId | NO ACTION | NO ACTION |
| FK-07 | ProjectMemberships | AddedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-08 | Submittals | ProjectId | Projects.ProjectId | NO ACTION | NO ACTION |
| FK-09 | Submittals | SpecSectionId | SpecSections.SpecSectionId | NO ACTION | NO ACTION |
| FK-10 | Submittals | ResponsibleCompanyId | ResponsibleCompanies.CompanyId | NO ACTION | NO ACTION |
| FK-11 | Submittals | CurrentRevisionId | Revisions.RevisionId | NO ACTION | NO ACTION |
| FK-12 | Submittals | CreatedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-13 | Revisions | SubmittalId | Submittals.SubmittalId | CASCADE | NO ACTION |
| FK-14 | Revisions | SubmittedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-15 | SubmittalDocuments | RevisionId | Revisions.RevisionId | CASCADE | NO ACTION |
| FK-16 | SubmittalDocuments | UploadedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-17 | Reviews | RevisionId | Revisions.RevisionId | CASCADE | NO ACTION |
| FK-18 | Reviews | ReviewerUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-19 | Reviews | AssignedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-20 | ReviewReassignments | ReviewId | Reviews.ReviewId | CASCADE | NO ACTION |
| FK-21 | ReviewReassignments | PriorReviewerUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-22 | ReviewReassignments | NewReviewerUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-23 | ReviewReassignments | ReassignedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-24 | Acknowledgements | RevisionId | Revisions.RevisionId | CASCADE | NO ACTION |
| FK-25 | Acknowledgements | AcknowledgedByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-26 | ReturnByOverrides | RevisionId | Revisions.RevisionId | CASCADE | NO ACTION |
| FK-27 | ReturnByOverrides | OverriddenByUserId | Users.UserId | NO ACTION | NO ACTION |
| FK-28 | StatusTransitions | SubmittalId | Submittals.SubmittalId | CASCADE | NO ACTION |
| FK-29 | StatusTransitions | RevisionId | Revisions.RevisionId | NO ACTION | NO ACTION |
| FK-30 | StatusTransitions | ChangedByUserId | Users.UserId | NO ACTION | NO ACTION |

### 4.2 Relationship Types and Cardinality

| From (Parent) | To (Child) | Cardinality | Optionality |
|---|---|---|---|
| Projects | ProjectSpecSections | 1 → 0..* | Optional |
| Projects | ProjectMemberships | 1 → 0..* | Optional |
| Projects | Submittals | 1 → 0..* | Optional |
| SpecSections | ProjectSpecSections | 1 → 0..* | Optional |
| SpecSections | Submittals | 1 → 0..* | Optional |
| ResponsibleCompanies | Submittals | 1 → 0..* | Optional |
| Users | Projects (CreatedBy) | 1 → 0..* | Optional |
| Users | ProjectMemberships | 1 → 0..* | Optional |
| Users | Submittals (CreatedBy) | 1 → 0..* | Optional |
| Users | Revisions (SubmittedBy) | 1 → 0..* | Optional |
| Users | Reviews (Reviewer) | 1 → 0..* | Optional |
| Users | Reviews (AssignedBy) | 1 → 0..* | Optional |
| Users | ReviewReassignments (Prior/New/ReassignedBy) | 1 → 0..* | Optional |
| Users | SubmittalDocuments (UploadedBy) | 1 → 0..* | Optional |
| Users | Acknowledgements (AcknowledgedBy) | 1 → 0..* | Optional |
| Users | StatusTransitions (ChangedBy) | 1 → 0..* | Optional |
| Users | ReturnByOverrides (OverriddenBy) | 1 → 0..* | Optional |
| Submittals | Revisions | 1 → 1..* | Required |
| Submittals | StatusTransitions | 1 → 1..* | Required (once submitted) |
| Revisions | SubmittalDocuments | 1 → 0..* | At least one before submission (app-enforced) |
| Revisions | Reviews | 1 → 0..1 | Optional; at most one |
| Revisions | Acknowledgements | 1 → 0..1 | Optional; at most one |
| Revisions | ReturnByOverrides | 1 → 0..* | Optional |
| Reviews | ReviewReassignments | 1 → 0..* | Optional; zero or more reassignment records per review |

### 4.3 Referential Integrity

| Domain Invariant | Database Enforcement |
|---|---|
| Every Submittal references a Project (RC-001) | FK-08 (References) + application check that Project.Status = 'Active' |
| Every Submittal references a SpecSection (RC-002) | FK-09 (References) + application check that SpecSection is selected for Project |
| Every Submittal references a ResponsibleCompany (RC-003) | FK-10 (References) + application check that Company.Status = 'Active' |
| Every Review references a User with TechnicalReviewer role (RC-004) | FK-18 (References) + application-layer role check |
| Every Submittal has at least one Revision (INV-S-001) | FK-11 (CurrentRevisionId non-null after commit) + application-level transaction invariant (see §7.4) |
| Every Revisions row belongs to a Submittal (INV-R-* root) | FK-13 |
| Every ReviewReassignment references a valid prior and new reviewer (INV-RR-002) | FK-21, FK-22 + Check constraint CC-27 |
| Revision child records cascade on revision delete | FK-15, FK-17, FK-24, FK-26 ON DELETE CASCADE |
| Review reassignment records cascade on review delete | FK-20 ON DELETE CASCADE |

### 4.4 Delete and Update Behaviors

| Table | On Parent Delete | On Parent Update |
|---|---|---|
| ProjectSpecSections (project deleted) | CASCADE | — |
| ProjectMemberships (project deleted) | CASCADE | — |
| Submittals (project deleted) | NO ACTION — projects cannot be deleted while they contain submittals | — |
| Revisions (submittal deleted) | CASCADE | — |
| SubmittalDocuments (revision deleted) | CASCADE | — |
| Reviews (revision deleted) | CASCADE | — |
| ReviewReassignments (review deleted) | CASCADE | — |
| Acknowledgements (revision deleted) | CASCADE | — |
| ReturnByOverrides (revision deleted) | CASCADE | — |
| StatusTransitions (submittal deleted) | CASCADE | — |
| StatusTransitions (revision deleted) | NO ACTION — submittal retains transitions with NULL RevisionId | — |
| All FK referencing Users | NO ACTION — users are never deleted; only deactivated | — |

**Note on cascade paths:** SQL Server disallows multiple cascade paths to the same table. `StatusTransitions` has FKs to both Submittals and Revisions; only the Submittals FK cascades to avoid ambiguity. Deleting a submittal cascades to its StatusTransitions; deleting a revision does not cascade to StatusTransitions (which is correct — status transitions belong to the submittal, not the revision).

---

## 5. Database Constraints

### 5.1 Unique Constraints

| ID | Table | Columns | Purpose |
|---|---|---|---|
| UC-01 | Projects | Number | Project numbers unique per tenant |
| UC-02 | SpecSections | Code | Spec section codes unique per tenant |
| UC-03 | Users | Email | User emails unique per tenant |
| UC-04 | ProjectSpecSections | (ProjectId, SpecSectionId) | PK enforces uniqueness |
| UC-05 | ProjectMemberships | (ProjectId, UserId) | PK enforces uniqueness |
| UC-06 | Submittals | (ProjectId, NumberSpecSectionCode, NumberSequence) | Submittal numbers unique per project |
| UC-07 | Revisions | (SubmittalId, RevisionNumber) | Revision numbers consecutive, unique per submittal |
| UC-08 | Reviews | RevisionId | At most one review per revision |
| UC-09 | Acknowledgements | RevisionId | At most one acknowledgement per revision |

### 5.2 Check Constraints

| ID | Table | Constraint | Purpose |
|---|---|---|---|
| CC-01 | Projects | `DefaultReviewPeriodDays >= 1` | INV-P-002 |
| CC-02 | Projects | `Status IN ('Active', 'Archived')` | Enumeration validity |
| CC-03 | Projects | `LEN(TRIM(Number)) > 0` | Non-empty number |
| CC-04 | SpecSections | `Status IN ('Active', 'Archived')` | Enumeration validity |
| CC-05 | SpecSections | `Code LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'` | V2 format |
| CC-06 | ResponsibleCompanies | `Type IN ('GeneralContractor', 'Subcontractor', 'Supplier', 'Consultant', 'Other')` | Enumeration validity |
| CC-07 | ResponsibleCompanies | `Status IN ('Active', 'Archived')` | Enumeration validity |
| CC-08 | Users | `Role IN ('Submitter', 'ProjectManager', 'TechnicalReviewer', 'SystemAdministrator')` | INV-U-003 |
| CC-09 | Users | `Status IN ('Active', 'Deactivated')` | Enumeration validity |
| CC-10 | Users | `(Status = 'Active' AND DeactivatedAt IS NULL) OR (Status = 'Deactivated' AND DeactivatedAt IS NOT NULL)` | INV-U-004 |
| CC-11 | Submittals | `Type IN ('ShopDrawing', 'ProductData', 'Sample', 'Mockup', 'OAndM', 'Warranty', 'Certification')` | Enumeration validity |
| CC-12 | Submittals | `Status IN ('Draft', 'Submitted', 'UnderReview', 'Approved', 'AwaitingAcknowledgement', 'Closed', 'RevisionRequired', 'Rejected', 'Withdrawn', 'Abandoned')` | STATE-001 |
| CC-13 | Submittals | `NumberSequence >= 1` | V1 validation |
| CC-14 | Submittals | `NumberSpecSectionCode LIKE '[0-9][0-9] [0-9][0-9] [0-9][0-9]'` | V1 / V2 |
| CC-15 | Submittals | `(Status IN ('Approved', 'Closed', 'Rejected', 'Withdrawn', 'Abandoned') AND ClosedAt IS NOT NULL) OR (Status NOT IN ('Approved', 'Closed', 'Rejected', 'Withdrawn', 'Abandoned') AND ClosedAt IS NULL)` | INV-S-008 |
| CC-16 | Revisions | `RevisionNumber >= 1` | INV-R-001 |
| CC-17 | Revisions | `(SubmittedAt IS NULL AND SubmittedByUserId IS NULL) OR (SubmittedAt IS NOT NULL AND SubmittedByUserId IS NOT NULL)` | INV-R-005 |
| CC-18 | Revisions | `ReturnByDate IS NULL OR SubmittedAt IS NULL OR ReturnByDate >= CAST(SubmittedAt AS DATE)` | INV-R-003 |
| CC-19 | Revisions | `PlannedReturnByDate IS NULL OR SubmittedAt IS NULL` | INV-R-004 |
| CC-20 | SubmittalDocuments | `SizeBytes >= 0` | V3 validation |
| CC-21 | Reviews | `Decision IS NULL OR Decision IN ('Approved', 'ApprovedAsNoted', 'ReviseAndResubmit', 'Rejected')` | Enumeration validity |
| CC-22 | Reviews | `(Decision IN ('ReviseAndResubmit', 'Rejected') AND Comments IS NOT NULL AND LEN(TRIM(Comments)) > 0) OR (Decision NOT IN ('ReviseAndResubmit', 'Rejected') OR Decision IS NULL)` | INV-RV-002 |
| CC-23 | Reviews | `(Decision IS NULL AND DecidedAt IS NULL) OR (Decision IS NOT NULL AND DecidedAt IS NOT NULL)` | INV-RV-003 |
| CC-24 | ReturnByOverrides | `PriorReturnByDate IS NULL OR NewReturnByDate <> PriorReturnByDate` | Override only if changed |
| CC-25 | StatusTransitions | `FromStatus <> ToStatus` | INV-ST-003 |
| CC-26 | StatusTransitions | `(ToStatus IN ('Withdrawn', 'Abandoned') AND Reason IS NOT NULL AND LEN(TRIM(Reason)) > 0) OR (ToStatus NOT IN ('Withdrawn', 'Abandoned'))` | INV-ST-001 |
| CC-27 | ReviewReassignments | `PriorReviewerUserId <> NewReviewerUserId` | INV-RR-002 |

### 5.3 Not Null Constraints

Not-null constraints are captured in §3.2 (the Nullable column). All columns not marked nullable are NOT NULL by default.

### 5.4 Other Data Integrity Constraints

| Constraint | Implementation |
|---|---|
| Append-only audit tables (StatusTransitions, ReturnByOverrides, ReviewReassignments) | Enforced by application (no UPDATE/DELETE API exists) + optional database permission restriction (no UPDATE/DELETE grant on these tables to the application's DB principal) |
| Review is immutable after decision (INV-RV-001) | Application-enforced (no update method exists when Decision IS NOT NULL); optional check constraint via trigger that prevents UPDATE of Decision/Comments/DecidedAt when they are already non-null |
| SubmittalNumber immutability (INV-S-004) | Check constraint via trigger that prevents UPDATE of NumberSpecSectionCode / NumberSequence on Submittals |
| Submittal immutable fields (INV-S-005) | Check constraint via trigger that prevents UPDATE of ProjectId, SpecSectionId, ResponsibleCompanyId, Type on Submittals |
| Submitted revision document immutability (INV-D-002) | Application-enforced; Revisions.SubmittedAt IS NULL is a precondition for insert/delete on SubmittalDocuments for that revision |

**Optional trigger set** (recommended for defense-in-depth; may be omitted if application-layer enforcement is considered sufficient):

| Trigger | Purpose |
|---|---|
| TR_Submittals_ImmutableFields | Prevent UPDATE of Number and reference fields |
| TR_Reviews_ImmutableDecision | Prevent UPDATE of Decision/Comments/DecidedAt after set |
| TR_StatusTransitions_NoUpdateNoDelete | Prevent UPDATE/DELETE |
| TR_ReturnByOverrides_NoUpdateNoDelete | Prevent UPDATE/DELETE |
| TR_ReviewReassignments_NoUpdateNoDelete | Prevent UPDATE/DELETE |

---

## 6. Indexing Strategy

### 6.1 Index Definitions

| # | Table | Index Name | Type | Columns | Purpose |
|---|---|---|---|---|---|
| IX-01 | Projects | UX_Projects_Number | Unique | (Number) | UC-01; lookup by project number |
| IX-02 | Projects | IX_Projects_Status | Nonclustered | (Status) INCLUDE (ProjectId, Name) | Dashboard "active projects" list |
| IX-03 | SpecSections | UX_SpecSections_Code | Unique | (Code) | UC-02; lookup by code |
| IX-04 | SpecSections | IX_SpecSections_Status | Nonclustered | (Status) INCLUDE (Code, Title) | Catalog filtering |
| IX-05 | ResponsibleCompanies | IX_ResponsibleCompanies_Status | Nonclustered | (Status) INCLUDE (Name) | Active company dropdown |
| IX-06 | Users | UX_Users_Email | Unique | (Email) | UC-03; login |
| IX-07 | Users | IX_Users_Role_Status | Nonclustered | (Role, Status) INCLUDE (DisplayName) | Reviewer dropdown, admin lists |
| IX-08 | ProjectSpecSections | IX_PSS_SpecSection | Nonclustered | (SpecSectionId, ProjectId) | Reverse lookup: "which projects selected this spec" |
| IX-09 | ProjectMemberships | IX_PM_User | Nonclustered | (UserId, ProjectId) | Reverse lookup: "which projects is this user in" |
| IX-10 | Submittals | UX_Submittals_Project_Number | Unique | (ProjectId, NumberSpecSectionCode, NumberSequence) | UC-06; submittal number lookup |
| IX-11 | Submittals | IX_Submittals_Project_Status | Nonclustered | (ProjectId, Status) INCLUDE (Title, CurrentRevisionId, ClosedAt) | Primary dashboard query: submittals by status per project |
| IX-12 | Submittals | IX_Submittals_Status | Nonclustered | (Status) INCLUDE (ProjectId) | Cross-project dashboard counts |
| IX-13 | Submittals | IX_Submittals_SpecSection | Nonclustered | (SpecSectionId) | Filter by spec section |
| IX-14 | Submittals | IX_Submittals_ResponsibleCompany | Nonclustered | (ResponsibleCompanyId) | Filter by company |
| IX-15 | Revisions | UX_Revisions_Submittal_Number | Unique | (SubmittalId, RevisionNumber) | UC-07 |
| IX-16 | Revisions | IX_Revisions_ReturnByDate | Nonclustered | (ReturnByDate) INCLUDE (SubmittalId, SubmittedAt) | Overdue query |
| IX-17 | Revisions | IX_Revisions_SubmittedBy | Nonclustered | (SubmittedByUserId, SubmittedAt DESC) | "My submitted revisions" |
| IX-18 | SubmittalDocuments | IX_Documents_Revision | Nonclustered | (RevisionId) | Load documents for a revision |
| IX-19 | Reviews | UX_Reviews_Revision | Unique | (RevisionId) | UC-08; one review per revision |
| IX-20 | Reviews | IX_Reviews_Reviewer_Undecided | Filtered Nonclustered | (ReviewerUserId) WHERE Decision IS NULL | "My assigned reviews": reviewer dashboard |
| IX-21 | Reviews | IX_Reviews_Decision_DecidedAt | Nonclustered | (Decision, DecidedAt DESC) | Reports on decisions over time |
| IX-22 | ReviewReassignments | IX_RR_Review | Nonclustered | (ReviewId, ReassignedAt) | Ordered reassignment history per review |
| IX-23 | Acknowledgements | UX_Acknowledgements_Revision | Unique | (RevisionId) | UC-09 |
| IX-24 | ReturnByOverrides | IX_RBO_Revision | Nonclustered | (RevisionId, OverriddenAt) | Audit history for a revision |
| IX-25 | StatusTransitions | IX_ST_Submittal_ChangedAt | Nonclustered | (SubmittalId, ChangedAt) | Audit history per submittal |
| IX-26 | StatusTransitions | IX_ST_ChangedAt | Nonclustered | (ChangedAt DESC) | Cross-submittal audit queries |

### 6.2 Unique Indexes

| Index | Columns | Enforces |
|---|---|---|
| UX_Projects_Number | Projects(Number) | UC-01 |
| UX_SpecSections_Code | SpecSections(Code) | UC-02 |
| UX_Users_Email | Users(Email) | UC-03 |
| UX_Submittals_Project_Number | Submittals(ProjectId, NumberSpecSectionCode, NumberSequence) | UC-06 |
| UX_Revisions_Submittal_Number | Revisions(SubmittalId, RevisionNumber) | UC-07 |
| UX_Reviews_Revision | Reviews(RevisionId) | UC-08 |
| UX_Acknowledgements_Revision | Acknowledgements(RevisionId) | UC-09 |

### 6.3 Composite Indexes

| Index | Leading Column(s) | Covering Purpose |
|---|---|---|
| IX_Submittals_Project_Status | (ProjectId, Status) | Filter+sort on project dashboard |
| IX_ST_Submittal_ChangedAt | (SubmittalId, ChangedAt) | Ordered audit trail per submittal |
| IX_RBO_Revision | (RevisionId, OverriddenAt) | Ordered override history per revision |
| IX_RR_Review | (ReviewId, ReassignedAt) | Ordered reassignment history per review |
| IX_Users_Role_Status | (Role, Status) | Role-filtered user lookups |
| IX_Revisions_SubmittedBy | (SubmittedByUserId, SubmittedAt DESC) | Recent submissions by user |

### 6.4 Indexing Considerations

**Query patterns driving the indexes:**

1. **Dashboard ("My Action Items")** — queries Submittals filtered by project + status. Covered by IX-11 and IX-12. For reviewers, queries Reviews filtered by ReviewerUserId where Decision IS NULL — covered by IX-20 (filtered index).
2. **Overdue Query** — queries Revisions where ReturnByDate < today and SubmittedAt IS NOT NULL and the submittal is not terminal. IX-16 covers the date filter; the join to Submittals uses IX-11.
3. **Submittal List Filters** — by project, spec section, responsible company, status. IX-11, IX-13, IX-14 cover these individually. Multi-filter queries may use IX-11 as the leading index and filter on the rest.
4. **Audit Trail View** — per-submittal status transitions. IX-25 (submittal + timestamp) provides ordered retrieval. Per-review reassignment history via IX-22.

**Indexes intentionally NOT created:**

- `Submittals.ProjectId` alone — covered by IX-11's leading column
- `Submittals.CreatedAt` — not a primary query driver; can be added later if reporting demands
- `Revisions.SubmittedAt` alone — covered by IX-16 (ReturnByDate lookup) or IX-17 (per-submitter)
- Filtered index on Submittals `WHERE Status NOT IN (...)` — would be a large fraction of rows; benefits don't justify maintenance cost
- Full-text index — v1 search is by structured filters, not free-text; not needed
- ReviewReassignments indexes beyond IX-22 — reassignment records are queried only per-review for audit; reverse lookups (e.g., "which reviews was user X reassigned out of") are not a v1 use case

**Maintenance considerations:**

- All nonclustered indexes on high-write tables (Submittals, Revisions) are kept narrow — INCLUDE columns are minimal, chosen only when they enable covering index usage for the primary dashboard query.
- The filtered index IX_Reviews_Reviewer_Undecided (IX-20) is a low-row-count index; it stays small because most reviews eventually get a decision, which causes the row to drop out of the filtered index.
- Triggers on Submittals, Reviews, StatusTransitions, ReturnByOverrides, ReviewReassignments (if used) add write overhead; recommend enabling only if the application-layer enforcement isn't trusted.

**Statistics:**

- Default SQL Server auto-create and auto-update statistics are enabled.
- For Revisions.ReturnByDate and Submittals.Status, consider sampling full-scan statistics due to skewed distributions (most submittals end in Approved/Closed; most revisions are not overdue).

---

## 7. Domain-to-Data Mapping

### 7.1 Domain Entity-to-Table Mapping

| Domain Entity | Database Table | Notes |
|---|---|---|
| Project | Projects | Direct mapping |
| ProjectSpecSection | ProjectSpecSections | Direct mapping (association entity) |
| ProjectMembership | ProjectMemberships | Direct mapping (association entity) |
| SpecSection | SpecSections | Direct mapping |
| ResponsibleCompany | ResponsibleCompanies | Direct mapping |
| User | Users | Business user table; authentication resides in AspNetUsers |
| Submittal | Submittals | Direct mapping; Number VO flattened to two columns |
| Revision | Revisions | Direct mapping |
| SubmittalDocument | SubmittalDocuments | Direct mapping; File VO flattened to five columns |
| Review | Reviews | Direct mapping |
| ReviewReassignment | ReviewReassignments | Direct mapping |
| Acknowledgement | Acknowledgements | Direct mapping |
| ReturnByOverride | ReturnByOverrides | Direct mapping |
| StatusTransition | StatusTransitions | Direct mapping |

### 7.2 Value Object-to-Column Mapping

| Value Object | Parent | Columns | Notes |
|---|---|---|---|
| SubmittalNumber | Submittal | NumberSpecSectionCode `NVARCHAR(8)`, NumberSequence `INT` | Two columns represent the composite VO. The rendered form `XX XX XX-NNN` is computed at display time, not stored. |
| SpecSectionCode | SpecSection | Code `NVARCHAR(8)` | Normalized form stored (single spaces, no leading/trailing whitespace). |
| FileReference | SubmittalDocument | FileName `NVARCHAR(255)`, ContentType `NVARCHAR(100)`, SizeBytes `BIGINT`, StoragePath `NVARCHAR(500)`, FileDescription `NVARCHAR(500)` | Five columns represent the VO. FileDescription renamed from Description to avoid ambiguity with other columns. |

### 7.3 Domain Relationship-to-Database Relationship Mapping

| Domain Relationship | Database Representation |
|---|---|
| Submittal owns Revisions (1 → 1..*) | FK `Revisions.SubmittalId` → `Submittals.SubmittalId`; `CurrentRevisionId` FK back to Revisions |
| Submittal owns StatusTransitions (1 → *) | FK `StatusTransitions.SubmittalId` → `Submittals.SubmittalId` |
| Revision owns SubmittalDocuments (1 → *) | FK `SubmittalDocuments.RevisionId` → `Revisions.RevisionId` |
| Revision owns Review (1 → 0..1) | FK `Reviews.RevisionId` → `Revisions.RevisionId` + UNIQUE constraint |
| Review owns ReviewReassignments (1 → *) | FK `ReviewReassignments.ReviewId` → `Reviews.ReviewId` |
| Revision owns Acknowledgement (1 → 0..1) | FK `Acknowledgements.RevisionId` → `Revisions.RevisionId` + UNIQUE constraint |
| Revision owns ReturnByOverrides (1 → *) | FK `ReturnByOverrides.RevisionId` → `Revisions.RevisionId` |
| Project owns ProjectSpecSections (1 → *) | FK `ProjectSpecSections.ProjectId` → `Projects.ProjectId` |
| Project owns ProjectMemberships (1 → *) | FK `ProjectMemberships.ProjectId` → `Projects.ProjectId` |
| Submittal references Project, SpecSection, ResponsibleCompany | FKs `Submittals.ProjectId`, `Submittals.SpecSectionId`, `Submittals.ResponsibleCompanyId` |
| Review references User (reviewer, assigner) | FKs `Reviews.ReviewerUserId`, `Reviews.AssignedByUserId` |
| ReviewReassignment references User (prior, new, reassigner) | FKs `ReviewReassignments.PriorReviewerUserId`, `NewReviewerUserId`, `ReassignedByUserId` |
| Acknowledgement references User | FK `Acknowledgements.AcknowledgedByUserId` |
| All entities reference User (created/changed/uploaded/etc.) | FKs on the respective tables |

### 7.4 Mapping Exceptions and Special Cases

#### EX-01 — Circular FK: Submittals ↔ Revisions (CurrentRevisionId)

**Issue:** The Domain Model states that every Submittal has `CurrentRevisionId` pointing to its highest-numbered revision (INV-S-002). This creates a circular FK:

- `Revisions.SubmittalId` → `Submittals.SubmittalId` (child → parent)
- `Submittals.CurrentRevisionId` → `Revisions.RevisionId` (parent → child)

**Resolution:**

- `Submittals.CurrentRevisionId` is declared nullable in the schema (see §3.2).
- The application creates the Submittal with `CurrentRevisionId = NULL`, then creates Revision 1, then UPDATEs the Submittal in the same transaction to set `CurrentRevisionId`.
- The database enforces the FK (FK-11) but does not enforce non-nullness. Non-nullness is enforced by:
  - Application-layer transactional invariant (INV-S-001)
  - A periodic integrity check job (not in v1 scope) or a reported query for NULLs (operational safeguard)
- This pattern is standard for circular FK relationships in SQL Server, which does not support deferrable foreign keys.

**Alternative considered and rejected:** Making `CurrentRevisionId` computed from `MAX(Revisions.RevisionNumber)` per submittal. Rejected because it requires a correlated subquery on every read of Submittals, which is more expensive than a stored FK for the common "list submittals with current revision" query.

#### EX-02 — SubmittalNumber value snapshot

**Issue:** `Submittals.NumberSpecSectionCode` duplicates a value from `SpecSections.Code`. Once set, it is immutable (INV-S-004) even if the spec section is later renamed.

**Resolution:**

- The duplication is intentional. The Submittal Number is a business identifier captured at creation. If a spec section's code were corrected in the catalog (rare, but possible), existing submittal numbers should not change — they were issued under the old code.
- No FK constraint links `NumberSpecSectionCode` to `SpecSections.Code`; the FK is `SpecSectionId`, which is stable.
- The Domain Model captures this: INV-S-004 (Number immutable) and INV-S-005 (SpecSectionId immutable) both hold.

#### EX-03 — User entity split: Users and AspNetUsers

**Issue:** The Domain Model has a User entity. ASP.NET Core Identity manages its own `AspNetUsers` table with authentication concerns.

**Resolution:**

- `AspNetUsers` (ASP.NET Core Identity) holds authentication: Id (matching Users.UserId), UserName, NormalizedUserName, Email, NormalizedEmail, PasswordHash, SecurityStamp, ConcurrencyStamp, EmailConfirmed, LockoutEnabled, LockoutEnd, AccessFailedCount, TwoFactorEnabled, and Identity's own audit fields.
- `Users` (this data model) holds business user data: UserId, Email, DisplayName, Role, Status, CreatedAt, DeactivatedAt.
- **Relationship:** `Users.UserId` (PK) is a 1:1 FK to `AspNetUsers.Id`. Both rows are created in the same transaction when the System Administrator provisions a user.
- `Users.Email` duplicates `AspNetUsers.Email` — intentional, so business queries don't require joining to Identity. Application keeps them synchronized.
- `Users.Role` is a custom single-role column, not ASP.NET Core Identity's `AspNetRoles` / `AspNetUserRoles`. Since the domain enforces exactly one role per user, storing it directly is simpler than the standard multi-role Identity mechanism.

#### EX-04 — Enum storage as strings

**Issue:** The Domain Model uses C# enumerations (SubmittalStatus, ReviewDecision, UserRole, etc.). These must be persisted.

**Resolution:**

- All enumerations are stored as `NVARCHAR` with `CHECK` constraints enumerating the valid values (see §5.2).
- This is a deliberate trade-off: string storage is slightly larger than integer storage, but enables direct querying, readable reports, and self-documenting data.
- The application uses EF Core value converters or equivalent to map enumeration values to strings bidirectionally.

#### EX-05 — Append-only audit tables

**Issue:** StatusTransitions, ReturnByOverrides, and ReviewReassignments are audit tables per the Domain Model. They must never be updated or deleted.

**Resolution:**

- No UPDATE/DELETE API exists in the application for these tables.
- Optional defense-in-depth: database-level permissions restricting UPDATE/DELETE for the application's DB user, or triggers (see §5.4).
- StatusTransitions cascades on parent Submittals delete (because history of a deleted submittal is meaningless); ReviewReassignments cascades on parent Reviews delete; ReturnByOverrides cascades on parent Revisions delete. No other delete path exists.

#### EX-06 — Concurrency control placement

**Issue:** The Domain Model §9.3 requires that concurrent modifications be handled (TR-DR-008).

**Resolution:**

- `ROWVERSION` columns are added to mutable aggregate-root tables: Projects, SpecSections, ResponsibleCompanies, Users, Submittals, Revisions, Reviews.
- Immutable tables (ProjectSpecSections, ProjectMemberships, SubmittalDocuments, Acknowledgements, ReturnByOverrides, ReviewReassignments, StatusTransitions) do not have `ROWVERSION` — they are insert-only (or insert-and-delete for association tables), so optimistic concurrency isn't needed.
- EF Core maps `ROWVERSION` to a concurrency token; conflicts surface as `DbUpdateConcurrencyException` at the application layer.

#### EX-07 — Submittal.Status denormalization

**Issue:** The Domain Model INV-S-007 states that `Submittal.Status` always equals the derived status of the current revision. The status is derived but must be persisted for query efficiency.

**Resolution:**

- `Submittals.Status` is a persisted column (denormalized).
- The application updates `Status` in the same transaction as the underlying state change (e.g., on decision recording, on acknowledgement).
- No database-level enforcement of the derivation exists (would require a trigger that reloads the current revision + review + acknowledgement and compares — too expensive).
- Integrity is maintained by application-layer invariants. A periodic reconciliation query (not in v1 scope) could verify no drift.
- This is a deliberate trade-off: query performance (list submittals by status) is prioritized over strict database-level enforcement of the derivation.

---

## 8. Conclusion

This document defines the logical data model of the Construction Submittal Tracker. It translates the Domain Model into a SQL Server schema of 14 tables (plus ASP.NET Core Identity infrastructure), each with defined columns, data types, primary keys, foreign keys, constraints, and indexes.

The model establishes:

- **Referential integrity** — foreign keys enforce relationships, with deliberate cascade behavior on child tables and restrictive behavior on parent tables (no deleting projects or users while dependents exist).
- **Data integrity** — unique constraints for business identifiers, check constraints for enumerations and ranges, not-null constraints for required fields.
- **Optimistic concurrency** — `ROWVERSION` columns on mutable aggregate roots.
- **Query performance** — a curated index set driven by the application's dashboard, overdue, and audit queries.
- **Domain fidelity** — value objects flattened to columns, entity relationships mapped to FKs, invariants enforced at the database where feasible, and documented exceptions where the application layer must enforce the rule.

The mapping exceptions in §7.4 document every case where the physical model diverges from a naive translation of the domain model — the circular FK, the SubmittalNumber snapshot, the User/AspNetUser split, enum storage, concurrency placement, and the denormalized Submittal status. These exceptions are deliberate and justified.

The document provides the specification for the next step: authoring the EF Core entity types, DbContext, and migration scripts that will materialize this schema in SQL Server.

---

*End of document.*
