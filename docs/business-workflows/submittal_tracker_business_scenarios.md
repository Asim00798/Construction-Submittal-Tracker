# Construction Submittal Tracker

## Business Workflow Scenarios

| Document Information | Details |
|---|---|
| **Document Type** | Business Workflow Scenario Catalog |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Initial Specification |
| **Aligned With** | Business Model v1.9, Technical Requirements Document v1.3, Domain Model v1.2, Domain Design v1.0, Application Design v1.2, Architecture Design v2.1, Module Design v1.2, ADR-0011, ADR-0017, Workflow Reference v2.1 |
| **Position in Document Set** | Companion to Business Model, Domain Model, and Workflow Reference |

---

## Table of Contents

1. [Document Overview](#1-document-overview)
   - [1.1 Purpose](#11-purpose)
   - [1.2 Scope](#12-scope)
   - [1.3 Notation and Conventions](#13-notation-and-conventions)
   - [1.4 References](#14-references)
2. [System Administrator Scenarios](#2-system-administrator-scenarios)
3. [Project Manager Scenarios](#3-project-manager-scenarios)
4. [Submitter Scenarios](#4-submitter-scenarios)
5. [Technical Reviewer Scenarios](#5-technical-reviewer-scenarios)
6. [Query and Read Scenarios](#6-query-and-read-scenarios)
7. [Cross-Cutting Scenarios](#7-cross-cutting-scenarios)
8. [Scenario-to-Rule Traceability](#8-scenario-to-rule-traceability)
9. [Scenario Index](#9-scenario-index)
10. [Conclusion](#10-conclusion)

---

## 1. Document Overview

### 1.1 Purpose

This document defines every business scenario that Submittal Tracker supports. Each scenario specifies what a role does, what preconditions must hold, what the system validates, what state changes result, and what rules the domain enforces.

The document is **business-focused** — it describes what a user is trying to accomplish and what the system does in response. It is **technical** in the sense that every scenario names the specific domain rules, entity methods, state transitions, and exceptions that implement it, so that a reader can trace from a business intent to the exact enforcement point.

This document does not describe layers, architecture, or persistence mechanics. Those are in Architecture Design, Application Design, and Infrastructure Design. It describes what the business supports, backed by the technical contracts that enforce it.

### 1.2 Scope

**In scope:**

- Every user-initiated business operation across all four roles.
- Query and read scenarios — dashboard, search, list, detail, and audit views.
- Cross-cutting authentication and self-service scenarios.
- For each scenario: actor, preconditions, trigger, main flow, exception flows, postconditions, rules enforced, state transitions, related scenarios.

**Out of scope:**

- Internal system operations without user initiation (e.g., interception, persistence commits).
- Layer-specific mechanics (DI registration, EF configuration, authorization handler internals).
- Deployment and cold-start sequencing — see Workflow Reference v2.1 §5.
- UI screens, layout, and navigation — see Presentation Design.

### 1.3 Notation and Conventions

Scenario IDs follow the pattern `WS-<ROLE>-<NNN>`:

| Prefix | Meaning |
|---|---|
| `WS-ADM` | System Administrator |
| `WS-PM` | Project Manager |
| `WS-SUB` | Submitter |
| `WS-REV` | Technical Reviewer |
| `WS-QRY` | Query / read |
| `WS-AUTH` | Cross-cutting authentication |

Each scenario uses the same template:

| Field | Meaning |
|---|---|
| **Actor** | The role that initiates the scenario. |
| **Preconditions** | What must be true before the scenario can start. |
| **Trigger** | The user action that initiates the scenario. |
| **Main Flow** | Numbered steps of the happy path. |
| **Exception Flows** | Where the flow can fail, and why. |
| **Postconditions** | What is true after the scenario completes successfully. |
| **Rules Enforced** | INV, CROSS, STATE, RULE references from Domain Model v1.2. |
| **State Transitions** | From → to, per Domain Model §6.4. |
| **Related Scenarios** | Cross-references. |

Rule references use the exact identifiers from Domain Model v1.2: `INV-xxx` (entity invariants), `CROSS-xxx` (cross-aggregate rules), `STATE-xxx` (lifecycle rules), `RULE-xxx` (additional business rules).

### 1.4 References

| Reference | Purpose |
|---|---|
| **Business Model v1.9** | Defines roles, responsibilities, and the submittal management process. |
| **Technical Requirements Document v1.3** | Defines functional requirements (TR-FR-001 through TR-FR-079). |
| **Domain Model v1.2** | Defines entities, invariants, business rules, and state transitions this document references. |
| **Domain Design v1.0** | Defines exception taxonomy and state transition patterns. |
| **Application Design v1.2** | Defines service method conventions and exception-to-HTTP mapping. |
| **Workflow Reference v2.1** | Defines role activation, cold start, and ball-in-court semantics that underpin these scenarios. |
| **ADR-0011** | Establishes that audit records are created inside domain methods. |
| **ADR-0017** | Establishes the aggregate-root discipline this document's scenarios operate within. |

> **Precedence.** Where this document contradicts the Domain Model or Business Model, those documents win. This document restates their rules in scenario form for operational use.

---

## 2. System Administrator Scenarios

The System Administrator gates all other roles. Every scenario in this section produces an entity or reference-data record that downstream roles depend on, per Workflow Reference §6.1.

### WS-ADM-001 — Provision a user account

- **Actor:** System Administrator
- **Preconditions:** Caller is authenticated with System Administrator role.
- **Trigger:** Administrator submits "new user" form with email, display name, role, initial password.

**Main Flow:**

1. Application service calls `IUserProvisioningService.CreateUserAsync(email, displayName, role, initialPassword)`.
2. System validates: email is RFC 5322 compliant, role is a valid `UserRole`, display name is 1–100 chars.
3. Infrastructure creates the Identity user record and the business User entity atomically in one transaction.
4. `User.Create` enforces INV-U-002 (Role immutable), INV-U-003 (Role is valid), and Email VO validation.
5. Transaction commits. Administrator communicates credentials out-of-band.

**Exception Flows:**

- Email already exists → `ConflictException` → HTTP 409.
- Invalid email format → `ValueObjectValidationException` → HTTP 400.
- Invalid role → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Identity user + business User entity exist with matching IDs. User can log in.
- **Rules Enforced:** INV-U-001, INV-U-002, INV-U-003, TR-FR-010, TR-FR-011.
- **State Transitions:** None (user starts Active).
- **Related Scenarios:** WS-ADM-002, WS-PM-007.

### WS-ADM-002 — Deactivate a user account

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target user exists and is Active.
- **Trigger:** Administrator selects a user and clicks "Deactivate."

**Main Flow:**

1. Application service loads the user via `IUserRepository.GetByIdAsync`.
2. Cross-entity check: CROSS-008 — user is not currently the assigned reviewer on any UnderReview submittal. If violated, throws `InvariantViolationException`.
3. `User.Deactivate(at)` transitions Status to Deactivated, sets `DeactivatedAt`.
4. Transaction commits.

**Exception Flows:**

- User already Deactivated → `InvalidStateTransitionException` → HTTP 400.
- User is reviewer on an UnderReview submittal → `InvariantViolationException` → HTTP 400.

- **Postconditions:** User cannot log in. Historical actions remain attributed to the user.
- **Rules Enforced:** INV-U-004, CROSS-008, TR-FR-013, TR-FR-014.
- **State Transitions:** `UserStatus.Active → UserStatus.Deactivated`.
- **Related Scenarios:** WS-ADM-003, WS-REV-\* (a reviewer must not be deactivated while UnderReview).

### WS-ADM-003 — Reactivate a user account

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target user exists and is Deactivated.
- **Trigger:** Administrator selects a deactivated user and clicks "Reactivate."

**Main Flow:**

1. Application service loads the user.
2. `User.Reactivate()` transitions Status to Active, clears `DeactivatedAt`.
3. Transaction commits.

**Exception Flows:**

- User already Active → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** User can log in again.
- **Rules Enforced:** INV-U-004.
- **State Transitions:** `UserStatus.Deactivated → UserStatus.Active`.
- **Related Scenarios:** WS-ADM-002.

### WS-ADM-004 — Reset a user password (admin-driven)

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target user exists.
- **Trigger:** Administrator selects a user and clicks "Reset Password," enters a new password.

**Main Flow:**

1. Application service invokes Identity's admin password-reset mechanism.
2. New password hashed and stored in `AspNetUsers.PasswordHash`.
3. Administrator communicates the new password out-of-band.

**Exception Flows:**

- Password fails policy (12+ chars, mixed case, digit, symbol) → `ConflictException` → HTTP 400.

- **Postconditions:** User can log in with the new password. Existing sessions are unaffected unless revoked separately.
- **Rules Enforced:** TR-SR-002, TRD §5.1 password policy.
- **State Transitions:** None.
- **Related Scenarios:** WS-AUTH-002 (user changes own password).

### WS-ADM-005 — Register a responsible company

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator.
- **Trigger:** Administrator submits "new company" form with name, type, optional contact info.

**Main Flow:**

1. Application service creates ResponsibleCompany via `ResponsibleCompany.Create(name, type)`.
2. `CompanyContact.Create` validates contact fields (if any provided): name ≤ 100 chars, phone 7–15 digits, email RFC 5322.
3. Company archived-then-reactivated rules not yet applicable; status starts Active.
4. Transaction commits.

**Exception Flows:**

- Invalid company type → `InvariantViolationException` → HTTP 400.
- Invalid contact fields → `ValueObjectValidationException` → HTTP 400.

- **Postconditions:** Company exists and can be referenced by submittals.
- **Rules Enforced:** INV-RC-001, INV-RC-002, INV-RC-003, TR-FR-020, TR-FR-021.
- **State Transitions:** None (`CompanyStatus.Active` on creation).
- **Related Scenarios:** WS-ADM-006, WS-ADM-007, WS-ADM-008, WS-SUB-001.

### WS-ADM-006 — Update a responsible company's contact information

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target company exists and is Active.
- **Trigger:** Administrator edits contact fields.

**Main Flow:**

1. Application service loads the company.
2. `ResponsibleCompany.UpdateContact(name, phone, email, notes)` — `EnsureActive` guard first.
3. `CompanyContact.Create` validates the new contact record.
4. Transaction commits.

**Exception Flows:**

- Company is Archived → `InvalidStateTransitionException` → HTTP 400.
- Invalid email format → `ValueObjectValidationException` → HTTP 400.

- **Postconditions:** Contact information updated. Company remains Active.
- **Rules Enforced:** INV-RC-003, EntityActiveGuard.
- **State Transitions:** None.
- **Related Scenarios:** WS-ADM-005, WS-ADM-007.

### WS-ADM-007 — Archive a responsible company

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target company exists and is Active.
- **Trigger:** Administrator clicks "Archive."

**Main Flow:**

1. Application service loads the company.
2. Cross-entity check: CROSS-007 — no Active submittal references this company. If any do, throws `InvariantViolationException`.
3. `ResponsibleCompany.Archive()` transitions Status to Archived.
4. Transaction commits.

**Exception Flows:**

- Company already Archived → `InvalidStateTransitionException` → HTTP 400.
- Active submittal references the company → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Company cannot be referenced by new submittals. Existing references remain valid (no data loss).
- **Rules Enforced:** CROSS-007, INV-RC-\*.
- **State Transitions:** `CompanyStatus.Active → CompanyStatus.Archived`.
- **Related Scenarios:** WS-ADM-008, WS-ADM-005.

### WS-ADM-008 — Reactivate a responsible company

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target company is Archived.
- **Trigger:** Administrator clicks "Reactivate."

**Main Flow:**

1. Application service loads the company.
2. `ResponsibleCompany.Reactivate()` transitions Status to Active.
3. Transaction commits.

**Exception Flows:**

- Company already Active → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Company can be referenced by new submittals again.
- **Rules Enforced:** INV-RC-\*.
- **State Transitions:** `CompanyStatus.Archived → CompanyStatus.Active`.
- **Related Scenarios:** WS-ADM-007.

### WS-ADM-009 — Add a spec section to the catalog

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator.
- **Trigger:** Administrator submits "new spec section" form with code (`XX XX XX` format) and title.

**Main Flow:**

1. Application service creates SpecSection via `SpecSection.Create(code, title)`.
2. `SpecSectionCode.Create` validates format: `^\d{2} \d{2} \d{2}$`, whitespace normalized.
3. Title length validated (1–200 chars).
4. Transaction commits.

**Exception Flows:**

- Invalid code format → `ValueObjectValidationException` → HTTP 400.
- Code already exists → `ConflictException` → HTTP 409 (UC-02 unique constraint).

- **Postconditions:** Spec section exists in the tenant catalog, available for project selection.
- **Rules Enforced:** INV-SS-001, INV-SS-002, INV-SS-003, TR-FR-023.
- **State Transitions:** None (`SpecSectionStatus.Active` on creation).
- **Related Scenarios:** WS-ADM-010, WS-ADM-011, WS-ADM-012, WS-PM-005.

### WS-ADM-010 — Rename a spec section

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target spec section exists and is Active.
- **Trigger:** Administrator edits the title.

**Main Flow:**

1. Application service loads the spec section.
2. `SpecSection.Rename(newTitle)` — `EnsureActive` guard first, then title validation.
3. Transaction commits.

**Exception Flows:**

- Spec section is Archived → `InvalidStateTransitionException` → HTTP 400.
- Invalid title → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Title updated. Existing submittals referencing this spec section retain their snapshot `NumberSpecSectionCode` (per Data Model EX-02).
- **Rules Enforced:** INV-SS-003, EntityActiveGuard.
- **State Transitions:** None.
- **Related Scenarios:** WS-ADM-009, WS-ADM-011.

### WS-ADM-011 — Archive a spec section

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target spec section exists and is Active.
- **Trigger:** Administrator clicks "Archive."

**Main Flow:**

1. Application service loads the spec section.
2. Cross-entity check: CROSS-006 — archiving is always permitted (no requirement to be unreferenced). `SpecSection.Archive()` transitions Status to Archived.
3. Transaction commits.

- **Postconditions:** Spec section cannot be added to new project selections. Existing project selections and existing submittals continue to function.
- **Rules Enforced:** CROSS-006.
- **State Transitions:** `SpecSectionStatus.Active → SpecSectionStatus.Archived`.
- **Related Scenarios:** WS-ADM-012, WS-PM-005.

### WS-ADM-012 — Reactivate a spec section

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator. Target spec section is Archived.
- **Trigger:** Administrator clicks "Reactivate."

**Main Flow:**

1. Application service loads the spec section.
2. `SpecSection.Reactivate()` transitions Status to Active.
3. Transaction commits.

**Exception Flows:**

- Spec section already Active → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Spec section can be selected by new projects.
- **Rules Enforced:** None beyond invariant.
- **State Transitions:** `SpecSectionStatus.Archived → SpecSectionStatus.Active`.
- **Related Scenarios:** WS-ADM-011.

---

## 3. Project Manager Scenarios

Project Manager scenarios create the project scope in which submittal work happens. Per Workflow Reference §6.2, the PM gates the Submitter's productive work and the Reviewer's decision recording.

### WS-PM-001 — Create a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager (`ProjectManagerOnly` policy). Spec section catalog is populated (Workflow Reference §5.1.2 step 2).
- **Trigger:** PM submits "new project" form with number, name, default review period in calendar days.

**Main Flow:**

1. Application service calls `ProjectsService.CreateProjectAsync(request)`.
2. `Project.Create(number, name, defaultReviewPeriodDays)` validates: number 1–50 chars, name 1–200 chars, review period ≥ 1.
3. Transaction commits.

**Exception Flows:**

- Duplicate project number → `ConflictException` → HTTP 409 (UC-01 unique constraint).
- Review period < 1 → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Project exists with Status = Active. No spec sections selected yet.
- **Rules Enforced:** INV-P-001, INV-P-002, INV-P-003, TR-FR-016, TR-FR-019.
- **State Transitions:** `ProjectStatus.Active` (on creation).
- **Related Scenarios:** WS-PM-004, WS-PM-005, WS-PM-007.

### WS-PM-002 — Archive a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member of the project. Project is Active.
- **Trigger:** PM clicks "Archive Project."

**Main Flow:**

1. Application service loads the project.
2. Cross-entity check: CROSS-009 — no non-terminal submittals exist under this project. If any do, throws `InvariantViolationException`.
3. `Project.Archive()` transitions Status to Archived.
4. Transaction commits.

**Exception Flows:**

- Project already Archived → `InvalidStateTransitionException` → HTTP 400.
- Non-terminal submittals exist → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Project cannot create new submittals (TR-FR-018). Existing terminal submittals remain readable.
- **Rules Enforced:** CROSS-009, TR-FR-017, TR-FR-018.
- **State Transitions:** `ProjectStatus.Active → ProjectStatus.Archived`.
- **Related Scenarios:** WS-PM-003.

### WS-PM-003 — Reactivate a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Project is Archived.
- **Trigger:** PM clicks "Reactivate."

**Main Flow:**

1. Application service loads the project.
2. `Project.Reactivate()` transitions Status to Active.
3. Transaction commits.

**Exception Flows:**

- Project already Active → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Project can accept new submittals again.
- **Rules Enforced:** TR-FR-017.
- **State Transitions:** `ProjectStatus.Archived → ProjectStatus.Active`.
- **Related Scenarios:** WS-PM-002.

### WS-PM-004 — Change the project's default review period

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Project is Active.
- **Trigger:** PM edits the default review period in days.

**Main Flow:**

1. Application service loads the project.
2. `Project.ChangeDefaultReviewPeriod(newDays)` — `EnsureActive` guard first, then `newDays ≥ 1` validation.
3. Transaction commits.

**Exception Flows:**

- Project is Archived → `InvalidStateTransitionException` → HTTP 400.
- `newDays < 1` → `InvariantViolationException` → HTTP 400.

- **Postconditions:** New default applies to future submissions only. Existing revisions' stored `ReturnByDate` are not recalculated (INV-R-003, CROSS-012).
- **Rules Enforced:** INV-P-002, CROSS-012, TR-FR-019.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-004, WS-SUB-005.

### WS-PM-005 — Select a spec section for a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Project is Active. Target spec section exists and is Active.
- **Trigger:** PM selects a spec section from the tenant catalog.

**Main Flow:**

1. Application service loads the project.
2. Cross-entity check: spec section exists and Status = Active.
3. `Project.SelectSpecSection(specSectionId, byUserId, at)` — `EnsureActive` guard, then idempotent add (no-op if already selected).
4. `ProjectSpecSection` record created with `SelectedByUserId` and `SelectedAt`.
5. Transaction commits.

**Exception Flows:**

- Spec section does not exist → `NotFoundException` → HTTP 404.
- Spec section is Archived → `InvariantViolationException` → HTTP 400 (archived sections cannot be newly selected).
- Project is Archived → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Submittals may now reference this spec section within the project.
- **Rules Enforced:** INV-PSS-001, CROSS-006 (archived not selectable), TR-FR-024.
- **State Transitions:** None.
- **Related Scenarios:** WS-ADM-009, WS-ADM-011, WS-PM-006, WS-SUB-001.

### WS-PM-006 — Deselect a spec section from a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Project is Active. Spec section is currently selected.
- **Trigger:** PM removes the spec section from the project's selection.

**Main Flow:**

1. Application service loads the project.
2. Cross-entity check: CROSS-005 — no submittal references this spec section in this project. If any do, throws `InvariantViolationException`.
3. `Project.DeselectSpecSection(specSectionId)` removes the `ProjectSpecSection` record.
4. Transaction commits.

**Exception Flows:**

- Submittal references the spec section → `InvariantViolationException` → HTTP 400.
- Spec section not selected → no-op (idempotent).

- **Postconditions:** Spec section no longer available for new submittals in this project.
- **Rules Enforced:** CROSS-005.
- **State Transitions:** None.
- **Related Scenarios:** WS-PM-005.

### WS-PM-007 — Add a member to a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Project is Active. Target user exists and is Active.
- **Trigger:** PM selects a user and clicks "Add to Project."

**Main Flow:**

1. Application service loads the project.
2. Cross-entity checks: user exists (`IUserQueryService`), user is Active, user is not already a member.
3. `Project.AddMember(userId, byUserId, at)` — `EnsureActive` guard, then idempotent add.
4. `ProjectMembership` record created with `AddedByUserId` and `AddedAt`.
5. Transaction commits.

**Exception Flows:**

- User does not exist → `NotFoundException` → HTTP 404.
- User is Deactivated → `InvariantViolationException` → HTTP 400.
- Project is Archived → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** User can now access project data per TR-FR-008.
- **Rules Enforced:** INV-PM-001, TR-FR-008, TR-FR-015.
- **State Transitions:** None.
- **Related Scenarios:** WS-PM-008, WS-ADM-001.

### WS-PM-008 — Remove a member from a project

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. User is currently a member.
- **Trigger:** PM selects a member and clicks "Remove."

**Main Flow:**

1. Application service loads the project.
2. `Project.RemoveMember(userId)` — `EnsureActive` guard, then remove from collection.
3. Transaction commits.

**Exception Flows:**

- Project is Archived → `InvalidStateTransitionException` → HTTP 400.
- User not a member → no-op.

- **Postconditions:** User loses access to project data.
- **Rules Enforced:** TR-FR-008.
- **State Transitions:** None.
- **Related Scenarios:** WS-PM-007.

### WS-PM-009 — Assign a reviewer to a submitted revision

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Submittal status = Submitted.
- **Trigger:** PM selects a Technical Reviewer and confirms assignment.

**Main Flow:**

1. Application service loads the submittal via `ISubmittalRepository.GetByIdAsync`.
2. Cross-entity checks:
   - CROSS-004: reviewer exists, has TechnicalReviewer role, is a project member.
   - For revision N+1: previous reviewer is offered as default suggestion (TR-FR-039) but PM must confirm explicitly (TR-FR-040).
3. `Submittal.AssignReviewer(reviewerUserId, assignedByUserId, at)` — `EnsureReviewerCanBeAssigned` guard (Status == Submitted), creates Review, transitions to UnderReview, appends `StatusTransition`.
4. Transaction commits.

**Exception Flows:**

- Reviewer not found → `NotFoundException` → HTTP 404.
- Reviewer role is not TechnicalReviewer → `InvariantViolationException` → HTTP 400.
- Reviewer is not a project member → `InvariantViolationException` → HTTP 400.
- Submittal status is not Submitted → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Review exists. Submittal status = UnderReview. Ball in court = Reviewer.
- **Rules Enforced:** CROSS-004, INV-RV-004, STATE-009, TR-FR-038, TR-FR-040, TR-FR-041.
- **State Transitions:** `SubmittalStatus.Submitted → SubmittalStatus.UnderReview` (T3).
- **Related Scenarios:** WS-PM-010, WS-REV-001 through WS-REV-004.

### WS-PM-010 — Reassign a reviewer during review

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Submittal status = UnderReview. Review has no decision.
- **Trigger:** PM selects a new Technical Reviewer and enters an optional reason.

**Main Flow:**

1. Application service loads the submittal.
2. Cross-entity check: CROSS-004 — new reviewer valid (TechnicalReviewer + project member).
3. `Submittal.ReassignReviewer(newReviewerUserId, reassignedByUserId, at, reason)` delegates to `Review.Reassign`.
4. Review appends `ReviewReassignment` audit record (per ADR-0011), updates `ReviewerUserId`, `AssignedByUserId`, `AssignedAt`.
5. Submittal status remains UnderReview (non-transition operation).
6. Transaction commits.

**Exception Flows:**

- Submittal status is not UnderReview → `InvalidStateTransitionException` → HTTP 400.
- New reviewer equals current reviewer → `InvariantViolationException` → HTTP 400 (INV-RR-002).
- Decision already recorded → `InvalidStateTransitionException` → HTTP 400 (INV-RV-001).

- **Postconditions:** New reviewer assigned. Prior reviewer's assignment retained in `ReviewReassignment` audit.
- **Rules Enforced:** INV-RR-001, INV-RR-002, INV-RV-001, TR-FR-042.
- **State Transitions:** None (UnderReview → UnderReview).
- **Related Scenarios:** WS-PM-009.

### WS-PM-011 — Set a planned Return-By date on a draft revision

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Submittal status = Draft.
- **Trigger:** PM selects a planned Return-By date for the current revision.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.SetPlannedReturnByDate(plannedDate)` — `EnsurePlannedReturnByDateCanBeSet` (Status == Draft), delegates to `CurrentRevision.SetPlannedReturnByDate`.
3. `PlannedReturnByDate` stored on the revision (not yet the effective `ReturnByDate`).
4. Transaction commits.

**Exception Flows:**

- Submittal not in Draft → `InvalidStateTransitionException` → HTTP 400.
- Revision already submitted → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Planned date stored. Will override computed date at submission time per CROSS-012.
- **Rules Enforced:** INV-R-004, CROSS-012, TR-FR-068.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-004, WS-SUB-005.

### WS-PM-012 — Override a Return-By date on a submitted revision

- **Actor:** Project Manager
- **Preconditions:** Caller is Project Manager and a member. Submittal status in {Submitted, UnderReview}.
- **Trigger:** PM enters a new Return-By date and an optional reason.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.OverrideReturnByDate(newDate, reason, overriddenByUserId, at)` — `EnsureReturnByDateCanBeOverridden` guard.
3. `Revision.OverrideReturnByDate` creates `ReturnByOverride` audit record with prior date, new date, user, timestamp, reason (per ADR-0011). `Revision.ReturnByDate` updated.
4. Transaction commits.

**Exception Flows:**

- Submittal status not in {Submitted, UnderReview} → `InvalidStateTransitionException` → HTTP 400.
- `newDate` equals current `ReturnByDate` → `InvariantViolationException` → HTTP 400 (INV-RBO-002 context).
- `newDate` precedes submission date → `InvariantViolationException` → HTTP 400 (INV-RBO-002).

- **Postconditions:** `Revision.ReturnByDate` updated. Prior value preserved in `ReturnByOverride` audit.
- **Rules Enforced:** INV-RBO-001, INV-RBO-002, TR-FR-069, TR-FR-070.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-004.

---

## 4. Submitter Scenarios

Submitter scenarios create, submit, and close submittals. Per Workflow Reference §6.3, the Submitter produces the revisions that trigger the reviewer's action.

### WS-SUB-001 — Create a submittal

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter and a project member. Project is Active. At least one spec section is selected for the project. At least one responsible company exists and is Active.
- **Trigger:** Submitter submits "new submittal" form with project, spec section, responsible company, type, title.

**Main Flow:**

1. Application service cross-checks: project Active (CROSS-001), spec section selected (CROSS-002), company Active (CROSS-003).
2. Application service calls `SubmittalNumberGenerator` to produce the next number for `(projectId, specSectionCode)`.
3. `Submittal.Create(projectId, specSectionId, responsibleCompanyId, type, number, title)` — initial revision created in Draft per INV-S-001.
4. Repository adds the aggregate. `SaveChanges` commits.
5. Revision 1 exists in Draft with no documents.

**Exception Flows:**

- Project not Active → `InvariantViolationException` → HTTP 400.
- Spec section not selected for project → `InvariantViolationException` → HTTP 400.
- Company not Active or missing → `InvariantViolationException` → HTTP 400.
- Submittal number collision (concurrency) → `ConcurrencyConflictException` → HTTP 409, user retries.

- **Postconditions:** Submittal exists in Draft. Ball in court = Submitter.
- **Rules Enforced:** INV-S-001, INV-S-002, INV-S-003, INV-S-004, INV-S-005, CROSS-001, CROSS-002, CROSS-003, CROSS-011, STATE-005, TR-FR-027, TR-FR-028, TR-FR-030, TR-FR-031.
- **State Transitions:** `SubmittalStatus.Draft` (on creation).
- **Related Scenarios:** WS-SUB-002, WS-SUB-004, WS-SUB-007.

### WS-SUB-002 — Add a document to the current draft revision

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = Draft.
- **Trigger:** Submitter uploads a file.

**Main Flow:**

1. Application service validates content type against allowlist, size ≤ 100 MB, magic-byte signature.
2. Application service calls `IFileStorageService.SaveAsync` to store the file. Returns a `FileReference`.
3. `Submittal.AddDocument(fileReference)` — `EnsureDocumentsCanBeAdded` (Status == Draft), delegates to `CurrentRevision.AddDocument`.
4. `SubmittalDocument` entity created.
5. `SaveChanges` commits both the file metadata row and the document row atomically.

**Exception Flows:**

- Submittal not in Draft → `InvalidStateTransitionException` → HTTP 400.
- File validation fails → `DomainException` → HTTP 400.
- Database commit fails after file save → orphan file on disk; database has no dangling reference.

- **Postconditions:** Revision 1 has one more document. Invariant STATE-008 (≥ 1 document before submission) is now closer to satisfiable.
- **Rules Enforced:** INV-D-001, INV-D-002, STATE-008 precondition, TR-FR-033.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-003, WS-SUB-004, WS-QRY-003.

### WS-SUB-003 — Remove a document from the current draft revision

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = Draft. Document belongs to current revision.
- **Trigger:** Submitter clicks "Remove" on a document.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.RemoveDocument(documentId)` — `EnsureDocumentsCanBeRemoved`, delegates to `CurrentRevision.RemoveDocument`.
3. Document removed from revision. File bytes may be orphaned on disk (deferred cleanup).
4. Transaction commits.

**Exception Flows:**

- Submittal not in Draft → `InvalidStateTransitionException` → HTTP 400.
- Document not owned by current revision → `PreconditionFailedException` → HTTP 400.

- **Postconditions:** Document no longer associated with the revision.
- **Rules Enforced:** INV-D-002.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-002.

### WS-SUB-004 — Submit the initial revision

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = Draft. Current revision has ≥ 1 document (STATE-008).
- **Trigger:** Submitter clicks "Submit."

**Main Flow:**

1. Application service loads the submittal.
2. Application service reads `project.DefaultReviewPeriodDays` via `IProjectQueryService`.
3. `Submittal.SubmitRevision(byUserId, submittedAt, projectDefaultReviewPeriodDays)` — Status == Draft branch → `SubmitInitialRevision`.
4. Domain: `EnsureCurrentRevisionHasDocuments` (STATE-008), `Revision.MarkSubmitted`.
5. `MarkSubmitted` computes: `effectiveReturnByDate = PlannedReturnByDate ?? submittedAt + projectDefaultReviewPeriodDays`. Validates ≥ submission date. Sets `SubmittedAt`, `SubmittedByUserId`, `ReturnByDate`.
6. `StatusTransition` appended (Draft → Submitted). Status becomes Submitted.
7. `SaveChanges` commits.

**Exception Flows:**

- Status not Draft → `InvalidStateTransitionException` → HTTP 400.
- No documents → `InvariantViolationException` → HTTP 400.
- `projectDefaultReviewPeriodDays < 1` → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Submittal status = Submitted. Ball in court = Project Manager (per Workflow Reference §11.1).
- **Rules Enforced:** INV-R-003, INV-R-005, INV-R-006, STATE-006, STATE-008, CROSS-012, TR-FR-032, TR-FR-034, TR-FR-035, TR-FR-037.
- **State Transitions:** `SubmittalStatus.Draft → SubmittalStatus.Submitted` (T1).
- **Related Scenarios:** WS-PM-009, WS-PM-011, WS-SUB-005.

### WS-SUB-005 — Create and submit a subsequent revision

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = RevisionRequired. Current (previous) revision's review decision = ReviseAndResubmit.
- **Trigger:** Submitter uploads new documents and clicks "Submit Revision N+1."

**Main Flow:**

1. Application service loads the submittal.
2. Application service reads `project.DefaultReviewPeriodDays`.
3. `Submittal.SubmitRevision(byUserId, submittedAt, projectDefaultReviewPeriodDays, documents)` — Status == RevisionRequired branch → `SubmitSubsequentRevision`.
4. Domain: `EnsureNewRevisionHasDocuments` (documents non-empty), `EnsurePreviousRevisionRequiresResubmission` (previous decision == ReviseAndResubmit).
5. `Revision.CreateNext` creates revision N+1; `AddDocuments` attaches new documents atomically.
6. Revision N+1 `.MarkSubmitted` computes its `ReturnByDate` independently (per CROSS-012). Sets `SubmittedAt`, `SubmittedByUserId`.
7. `SetCurrentRevision` updates `CurrentRevisionId` and appends revision N+1 to the aggregate.
8. `StatusTransition` appended (RevisionRequired → Submitted). Status = Submitted.
9. `SaveChanges` commits.

**Exception Flows:**

- Status not RevisionRequired → `InvalidStateTransitionException` → HTTP 400.
- Previous decision is not ReviseAndResubmit → `InvalidStateTransitionException` → HTTP 400 (STATE-007).
- Documents empty → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Revision N+1 exists in Submitted state with its own `ReturnByDate` and documents. Status = Submitted. Ball in court = Project Manager (must confirm reviewer assignment per TR-FR-040).
- **Rules Enforced:** INV-R-001, INV-R-002, INV-R-003, INV-R-005, INV-R-006, STATE-007, STATE-008, CROSS-012, TR-FR-048, TR-FR-049, TR-FR-050, TR-FR-051, TR-FR-052, TR-FR-053, TR-FR-054, TR-FR-055.
- **State Transitions:** `SubmittalStatus.RevisionRequired → SubmittalStatus.Submitted` (T9).
- **Related Scenarios:** WS-REV-003, WS-PM-009, WS-SUB-004.

### WS-SUB-006 — Acknowledge an Approved as Noted decision

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = AwaitingAcknowledgement. Current revision's review decision = ApprovedAsNoted.
- **Trigger:** Submitter clicks "Acknowledge," optionally enters comments.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.Acknowledge(acknowledgedByUserId, comments, at)` — `EnsureAcknowledgementCanBeRecorded` (Status == AwaitingAcknowledgement), `EnsureDecisionCanBeAcknowledged` (decision == ApprovedAsNoted).
3. `Revision.CreateAcknowledgement` creates Acknowledgement entity with `AcknowledgedByUserId`, `AcknowledgedAt`, optional `Comments`.
4. `StatusTransition` appended (AwaitingAcknowledgement → Closed). Status = Closed. `ClosedAt = at`.
5. `SaveChanges` commits.

**Exception Flows:**

- Status not AwaitingAcknowledgement → `InvalidStateTransitionException` → HTTP 400.
- Decision not ApprovedAsNoted → `InvariantViolationException` → HTTP 400.

- **Postconditions:** Submittal status = Closed (terminal). Acknowledgement record persisted. Reviewer's comments retrievable via RULE-ACK-001.
- **Rules Enforced:** INV-ACK-001, RULE-ACK-001, STATE-010, TR-FR-056, TR-FR-057, TR-FR-058, TR-FR-059.
- **State Transitions:** `SubmittalStatus.AwaitingAcknowledgement → SubmittalStatus.Closed` (T8).
- **Related Scenarios:** WS-REV-002.

### WS-SUB-007 — Withdraw a draft submittal

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = Draft.
- **Trigger:** Submitter clicks "Withdraw," enters a reason.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.Withdraw(reason, withdrawnByUserId, at)` — `EnsureCanBeWithdrawn` (Status == Draft), `EnsureWithdrawalReasonProvided` (reason non-empty).
3. `StatusTransition` appended (Draft → Withdrawn, with reason). Status = Withdrawn. `ClosedAt = at`.
4. `SaveChanges` commits.

**Exception Flows:**

- Status not Draft → `InvalidStateTransitionException` → HTTP 400.
- Reason empty → `InvariantViolationException` → HTTP 400 (INV-ST-001).

- **Postconditions:** Submittal status = Withdrawn (terminal). Not equivalent to Rejected.
- **Rules Enforced:** INV-ST-001, STATE-003, TR-FR-062, TR-FR-064, TR-FR-065.
- **State Transitions:** `SubmittalStatus.Draft → SubmittalStatus.Withdrawn` (T2).
- **Related Scenarios:** WS-SUB-001.

### WS-SUB-008 — Abandon a submittal in Revision Required

- **Actor:** Submitter
- **Preconditions:** Caller is Submitter. Submittal status = RevisionRequired.
- **Trigger:** Submitter clicks "Abandon," enters a reason.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.Abandon(reason, abandonedByUserId, at)` — `EnsureCanBeAbandoned` (Status == RevisionRequired), `EnsureAbandonmentReasonProvided` (reason non-empty).
3. `StatusTransition` appended (RevisionRequired → Abandoned, with reason). Status = Abandoned. `ClosedAt = at`.
4. `SaveChanges` commits.

**Exception Flows:**

- Status not RevisionRequired → `InvalidStateTransitionException` → HTTP 400.
- Reason empty → `InvariantViolationException` → HTTP 400 (INV-ST-001).

- **Postconditions:** Submittal status = Abandoned (terminal). Replacement requires a new submittal.
- **Rules Enforced:** INV-ST-001, STATE-003, TR-FR-063, TR-FR-064, TR-FR-065.
- **State Transitions:** `SubmittalStatus.RevisionRequired → SubmittalStatus.Abandoned` (T10).
- **Related Scenarios:** WS-REV-003, WS-SUB-005.

---

## 5. Technical Reviewer Scenarios

Reviewer scenarios record the technical decision on a submitted revision. Per Workflow Reference §6.4, the Reviewer acts on revisions the Submitter produced and the Project Manager assigned. Each of the four decisions is a distinct scenario because they have different rules, different state transitions, and different downstream consequences.

### WS-REV-001 — Record an Approved decision

- **Actor:** Technical Reviewer
- **Preconditions:** Caller is the assigned reviewer. Submittal status = UnderReview.
- **Trigger:** Reviewer clicks "Record Decision → Approved."

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.RecordDecision(reviewerUserId, Approved, comments, at)` — `EnsureDecisionCanBeRecorded` (Status == UnderReview), `EnsureAssignedReviewer` (caller == `review.ReviewerUserId`).
3. `Review.RecordDecision` validates: decision enum defined, no existing decision (INV-RV-001), comments optional for Approved.
4. `Review.Decision`, `DecidedAt` set. `StatusTransition` appended (UnderReview → Approved). Status = Approved. `ClosedAt = at`.
5. `SaveChanges` commits.

**Exception Flows:**

- Status not UnderReview → `InvalidStateTransitionException` → HTTP 400.
- Caller not assigned reviewer → `PreconditionFailedException` → HTTP 400 / 403.
- Decision already recorded → `InvalidStateTransitionException` → HTTP 400.

- **Postconditions:** Submittal status = Approved (terminal). No acknowledgement required.
- **Rules Enforced:** INV-RV-001, INV-RV-002 (not applicable for Approved), INV-RV-003, INV-RV-004, STATE-003, TR-FR-043, TR-FR-045 (comments optional), TR-FR-046, TR-FR-047.
- **State Transitions:** `SubmittalStatus.UnderReview → SubmittalStatus.Approved` (T4).
- **Related Scenarios:** WS-PM-009.

### WS-REV-002 — Record an Approved as Noted decision

- **Actor:** Technical Reviewer
- **Preconditions:** Caller is the assigned reviewer. Submittal status = UnderReview.
- **Trigger:** Reviewer clicks "Record Decision → Approved as Noted," enters comments (optional).

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.RecordDecision(reviewerUserId, ApprovedAsNoted, comments, at)` — same guards as WS-REV-001.
3. `Review.RecordDecision` sets `Decision`, `DecidedAt`. Comments stored (optional but recommended — they are what the Submitter will acknowledge).
4. `StatusTransition` appended (UnderReview → AwaitingAcknowledgement). Status = AwaitingAcknowledgement.
5. `SaveChanges` commits.

**Exception Flows:** Same as WS-REV-001.

- **Postconditions:** Submittal status = AwaitingAcknowledgement. Ball in court = Submitter (per Workflow Reference §11.1). The Submitter must acknowledge to close.
- **Rules Enforced:** INV-RV-001, INV-RV-002 (not applicable for ApprovedAsNoted), INV-RV-003, TR-FR-043, TR-FR-044, TR-FR-046, TR-FR-060 (no acknowledgement requirement for the Reviewer's side).
- **State Transitions:** `SubmittalStatus.UnderReview → SubmittalStatus.AwaitingAcknowledgement` (T5).
- **Related Scenarios:** WS-SUB-006.

### WS-REV-003 — Record a Revise and Resubmit decision

- **Actor:** Technical Reviewer
- **Preconditions:** Caller is the assigned reviewer. Submittal status = UnderReview.
- **Trigger:** Reviewer clicks "Record Decision → Revise and Resubmit," enters required comments.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.RecordDecision(reviewerUserId, ReviseAndResubmit, comments, at)` — same base guards.
3. `Review.RecordDecision`: `EnsureCommentsProvidedWhenRequired` (INV-RV-002 — comments non-empty for ReviseAndResubmit).
4. `Decision`, `DecidedAt`, `Comments` set. `StatusTransition` appended (UnderReview → RevisionRequired). Status = RevisionRequired.
5. `SaveChanges` commits.

**Exception Flows:**

- Status not UnderReview → `InvalidStateTransitionException` → HTTP 400.
- Comments empty → `InvariantViolationException` → HTTP 400 (INV-RV-002).

- **Postconditions:** Submittal status = RevisionRequired. Ball in court = Submitter (must create revision N+1 or abandon).
- **Rules Enforced:** INV-RV-001, INV-RV-002, INV-RV-003, TR-FR-043, TR-FR-045, TR-FR-048, TR-FR-049.
- **State Transitions:** `SubmittalStatus.UnderReview → SubmittalStatus.RevisionRequired` (T6).
- **Related Scenarios:** WS-SUB-005, WS-SUB-008.

### WS-REV-004 — Record a Rejected decision

- **Actor:** Technical Reviewer
- **Preconditions:** Caller is the assigned reviewer. Submittal status = UnderReview.
- **Trigger:** Reviewer clicks "Record Decision → Rejected," enters required comments.

**Main Flow:**

1. Application service loads the submittal.
2. `Submittal.RecordDecision(reviewerUserId, Rejected, comments, at)`.
3. `Review.RecordDecision`: comments required (INV-RV-002).
4. `Decision`, `DecidedAt`, `Comments` set. `StatusTransition` appended (UnderReview → Rejected). Status = Rejected. `ClosedAt = at`.
5. `SaveChanges` commits.

**Exception Flows:** Same as WS-REV-003.

- **Postconditions:** Submittal status = Rejected (terminal). No further transitions. Replacement requires a new submittal (per Business Model §8.5).
- **Rules Enforced:** INV-RV-001, INV-RV-002, INV-RV-003, STATE-003, TR-FR-043, TR-FR-045, TR-FR-047.
- **State Transitions:** `SubmittalStatus.UnderReview → SubmittalStatus.Rejected` (T7).
- **Related Scenarios:** WS-SUB-001 (replacement via new submittal).

---

## 6. Query and Read Scenarios

Query scenarios return data but do not change state. Per Application Design §3.4 (QM-01 through QM-04), queries delegate to query contracts, never load entities, and return DTOs.

### WS-QRY-001 — View the dashboard (reminders and summary)

- **Actor:** All authenticated roles
- **Preconditions:** Caller is authenticated.
- **Trigger:** User navigates to the home dashboard.

**Main Flow:**

1. `DashboardService` composes results from `ISubmittalQueryService`, `IProjectQueryService`, `ICurrentUserService`.
2. Queries execute sequentially against the shared scoped `DbContext` (per Application Design §5.2 RQ-04, corrected to sequential).
3. Results shaped by role:
   - **Submitter:** submittals they own that are AwaitingAcknowledgement or RevisionRequired.
   - **Project Manager:** submittals in projects they manage that are Submitted (awaiting reviewer assignment) and submittals approaching or past `ReturnByDate`.
   - **Technical Reviewer:** submittals in UnderReview where they are the assigned reviewer; approaching or past `ReturnByDate`.
   - **System Administrator:** system counts and overview.
4. Results returned as DTOs; view renders.

**Exception Flows:**

- Caller unauthenticated → `AuthorizationException` → HTTP 403.

- **Postconditions:** None (read-only).
- **Rules Enforced:** TR-FR-075, TR-FR-074 (reminders).
- **State Transitions:** None.
- **Related Scenarios:** WS-QRY-002.

### WS-QRY-002 — Search and filter submittals

- **Actor:** All authenticated roles (results filtered by authorization)
- **Preconditions:** Caller is authenticated.
- **Trigger:** User submits filter criteria (project, spec section, status, responsible company, reviewer, due-date range, overdue flag, search term).

**Main Flow:**

1. Controller binds filter into `SubmittalListFilter` (all optional properties, per PF-01).
2. Application service delegates to `ISubmittalQueryService.ListAsync(filter, page, pageSize)`.
3. Query implementation applies authorization filter (project membership, assigned-reviewer isolation for TechnicalReviewer role).
4. Query projects into `SubmittalListItemDto`, applies pagination (server-side), returns `PagedResult<SubmittalListItemDto>`.

**Exception Flows:**

- Caller unauthenticated → `AuthorizationException` → HTTP 403.
- Page size exceeds cap → capped at 100.

- **Postconditions:** None (read-only).
- **Rules Enforced:** TR-FR-008, TR-FR-009, TR-FR-076, TR-FR-077.
- **State Transitions:** None.
- **Related Scenarios:** WS-QRY-003.

### WS-QRY-003 — View submittal details and revision history

- **Actor:** All authenticated roles with project access
- **Preconditions:** Caller is a project member (or System Administrator) with access to this submittal.
- **Trigger:** User clicks a submittal in a list.

**Main Flow:**

1. Application service verifies access via `IProjectQueryService.IsMember` (System Administrator bypasses per TR-FR-008).
2. `ISubmittalQueryService.GetByIdAsync` returns `SubmittalDetailsDto` with all revisions, their decisions, and documents.
3. Historical revisions and their decisions are included unmodified (INV-R-006, INV-RV-001).
4. Documents are listed with their metadata (via `IFileStorageService.GetMetadataAsync` per file, projected per File Storage Design v2.0).
5. View renders details.

**Exception Flows:**

- Caller not a project member → `AuthorizationException` → HTTP 403.
- Submittal not found → `NotFoundException` → HTTP 404.

- **Postconditions:** None (read-only).
- **Rules Enforced:** TR-FR-008, TR-FR-051, TR-FR-052, TR-FR-053.
- **State Transitions:** None.
- **Related Scenarios:** WS-SUB-002, WS-SUB-003, WS-QRY-004.

### WS-QRY-004 — View submittal audit trail

- **Actor:** All authenticated roles with project access
- **Preconditions:** Caller is a project member (or System Administrator) with access to this submittal.
- **Trigger:** User opens the "History" tab on a submittal.

**Main Flow:**

1. Application service delegates to `ISubmittalQueryService.GetAuditHistoryAsync(submittalId)`.
2. Query returns `StatusTransition`s ordered by `ChangedAt`, with `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAt`, `Reason`.
3. Related audit records (`ReturnByOverride`s, `ReviewReassignment`s) are also exposed via the query contract.
4. View renders the ordered audit trail.

**Exception Flows:**

- Caller not a project member → `AuthorizationException` → HTTP 403.

- **Postconditions:** None (read-only).
- **Rules Enforced:** INV-ST-002 (immutability), RULE-ACK-001, TR-FR-047.
- **State Transitions:** None.
- **Related Scenarios:** WS-QRY-003.

### WS-QRY-005 — View project list and details

- **Actor:** All authenticated roles (results filtered by membership)
- **Preconditions:** Caller is authenticated.
- **Trigger:** User navigates to project list or project details.

**Main Flow:**

1. Application service delegates to `IProjectQueryService`.
2. List returns only projects the caller is a member of (System Administrator sees all).
3. Details include: project metadata, selected spec sections, members, submittal counts, default review period.

**Exception Flows:**

- Caller not a project member → `AuthorizationException` → HTTP 403.

- **Postconditions:** None (read-only).
- **Rules Enforced:** TR-FR-008.
- **State Transitions:** None.
- **Related Scenarios:** WS-PM-001.

### WS-QRY-006 — View user list (System Administrator only)

- **Actor:** System Administrator
- **Preconditions:** Caller is System Administrator.
- **Trigger:** Administrator navigates to user management.

**Main Flow:**

1. Application service delegates to `IUserQueryService.ListAsync(filter, page, pageSize)`.
2. Query returns `UserListItemDto` (display name, email, role, status) with pagination.
3. Active and deactivated users filterable.

**Exception Flows:**

- Caller not System Administrator → `AuthorizationException` → HTTP 403.

- **Postconditions:** None (read-only).
- **Rules Enforced:** TR-FR-004.
- **State Transitions:** None.
- **Related Scenarios:** WS-ADM-001, WS-ADM-002.

---

## 7. Cross-Cutting Scenarios

### WS-AUTH-001 — Sign in / sign out

- **Actor:** All authenticated roles
- **Preconditions:** User has a provisioned account.
- **Trigger:** User submits credentials (sign in) or clicks "Sign out."

**Main Flow (sign in):**

1. Controller invokes `SignInManager.PasswordSignInAsync(email, password)`.
2. On success: cookie issued (HttpOnly, Secure in production, SameSite=Strict, 60-min sliding expiry). User redirected to originally requested URL or dashboard.
3. On failure: generic error (no user enumeration).

**Main Flow (sign out):**

1. Controller invokes `SignInManager.SignOutAsync`.
2. Cookie cleared. Redirect to login.

**Exception Flows:**

- Invalid credentials → re-render with generic error.
- Account deactivated → same generic error (no enumeration).
- Lockout active (5 failed attempts) → 15-min lockout message.

- **Postconditions:** Authenticated cookie present (sign in) or absent (sign out).
- **Rules Enforced:** TR-FR-001, TR-FR-014, TRD §5.1 lockout policy, Security Design §3.
- **State Transitions:** None.
- **Related Scenarios:** WS-AUTH-002, WS-ADM-002.

### WS-AUTH-002 — Change own password

- **Actor:** All authenticated roles
- **Preconditions:** Caller is authenticated.
- **Trigger:** User submits "change password" form (current password, new password, confirmation).

**Main Flow:**

1. Controller invokes `UserManager.ChangePasswordAsync`.
2. Identity validates current password and new-password policy (12+ chars, mixed case, digit, symbol).
3. New password hashed and stored.
4. User redirected with confirmation.

**Exception Flows:**

- Current password incorrect → re-render with error.
- New password fails policy → re-render with error.

- **Postconditions:** Password changed. User can log in with the new password.
- **Rules Enforced:** TR-FR-012, TR-SR-002, TRD §5.1 password policy.
- **State Transitions:** None.
- **Related Scenarios:** WS-ADM-004, WS-AUTH-001.

---

## 8. Scenario-to-Rule Traceability

This section indexes every rule in Domain Model v1.2 to the scenarios that exercise or enforce it. Used for QA coverage and for verifying that every rule has at least one scenario that produces it.

### Cross-Aggregate Rules (CROSS)

| Rule | Description | Enforced By Scenario(s) |
|---|---|---|
| **CROSS-001** | Submittal's `ProjectId` references an Active Project | WS-SUB-001 |
| **CROSS-002** | Submittal's `SpecSectionId` is selected for its Project | WS-SUB-001 |
| **CROSS-003** | Submittal's `ResponsibleCompanyId` references an Active Company | WS-SUB-001 |
| **CROSS-004** | Review's `ReviewerUserId` references a TechnicalReviewer who is a project member | WS-PM-009, WS-PM-010 |
| **CROSS-005** | `ProjectSpecSection` cannot be removed while any submittal references it | WS-PM-006 |
| **CROSS-006** | SpecSection referenced by submittal cannot be deleted; archiving always permitted | WS-ADM-011, WS-PM-005 |
| **CROSS-007** | ResponsibleCompany cannot be archived while any Active submittal references it | WS-ADM-007 |
| **CROSS-008** | User cannot be deactivated while assigned as reviewer on any UnderReview submittal | WS-ADM-002 |
| **CROSS-009** | Project cannot be archived while it has any non-terminal submittals | WS-PM-002 |
| **CROSS-010** | User performing an action must have appropriate role and project membership | All scenarios (authorization layer) |
| **CROSS-011** | `SubmittalNumber` unique per (`ProjectId`, `SpecSectionCode`) | WS-SUB-001 |
| **CROSS-012** | At submission, `ReturnByDate = PlannedReturnByDate ?? submittedAt + project default` | WS-SUB-004, WS-SUB-005, WS-PM-011, WS-PM-012 |

### State Machine Rules (STATE)

| Rule | Description | Enforced By Scenario(s) |
|---|---|---|
| **STATE-001** | Status is always a `SubmittalStatus` value | All WS-SUB and WS-REV scenarios |
| **STATE-002** | Status always equals the derived status | All WS-SUB and WS-REV scenarios |
| **STATE-003** | Terminal status cannot transition to any other status | Implicit in all scenario preconditions |
| **STATE-004** | Every status change creates a `StatusTransition` record | WS-SUB-004, WS-SUB-005, WS-SUB-006, WS-SUB-007, WS-SUB-008, WS-REV-001 through WS-REV-004, WS-PM-009 |
| **STATE-005** | Submittal in Draft has exactly one revision with `SubmittedAt == null` | WS-SUB-001, WS-SUB-004 |
| **STATE-006** | Non-Draft status (except Withdrawn/Abandoned) has at least one submitted revision | WS-SUB-004, WS-SUB-005 |
| **STATE-007** | New revision only when current revision has ReviseAndResubmit | WS-SUB-005 |
| **STATE-008** | Revision only submitted when it has at least one document | WS-SUB-004, WS-SUB-005 |
| **STATE-009** | Reviewer only assigned to a submitted revision with no existing review | WS-PM-009 |
| **STATE-010** | Acknowledgement only for ApprovedAsNoted decision | WS-SUB-006 |

### Entity Invariants (INV)

The complete INV list (`INV-P-*`, `INV-PSS-*`, `INV-PM-*`, `INV-SS-*`, `INV-RC-*`, `INV-U-*`, `INV-S-*`, `INV-R-*`, `INV-D-*`, `INV-RV-*`, `INV-ACK-*`, `INV-RBO-*`, `INV-RR-*`, `INV-ST-*`) is enforced by the entity methods named in each scenario's Main Flow. No scenario exercises an invariant that is not already enforced by a domain method — the domain is the sole authority.

### Additional Business Rules (RULE)

| Rule | Description | Enforced By Scenario(s) |
|---|---|---|
| **RULE-ACK-001** | Acknowledged comments retrieved via `Revision.Review.Comments`, no copy stored | WS-SUB-006, WS-QRY-004 |

---

## 9. Scenario Index

Quick-reference index of all 38 business scenarios.

| ID | Name | Actor | Changes State? |
|---|---|---|---|
| **WS-ADM-001** | Provision a user account | System Administrator | No (creates user) |
| **WS-ADM-002** | Deactivate a user account | System Administrator | Yes (User.Active → Deactivated) |
| **WS-ADM-003** | Reactivate a user account | System Administrator | Yes (User.Deactivated → Active) |
| **WS-ADM-004** | Reset a user password | System Administrator | No (Identity only) |
| **WS-ADM-005** | Register a responsible company | System Administrator | No (creates company) |
| **WS-ADM-006** | Update a company's contact info | System Administrator | No (mutates contact) |
| **WS-ADM-007** | Archive a responsible company | System Administrator | Yes (Company.Active → Archived) |
| **WS-ADM-008** | Reactivate a responsible company | System Administrator | Yes (Company.Archived → Active) |
| **WS-ADM-009** | Add a spec section to the catalog | System Administrator | No (creates spec section) |
| **WS-ADM-010** | Rename a spec section | System Administrator | No (mutates title) |
| **WS-ADM-011** | Archive a spec section | System Administrator | Yes (SpecSection.Active → Archived) |
| **WS-ADM-012** | Reactivate a spec section | System Administrator | Yes (SpecSection.Archived → Active) |
| **WS-PM-001** | Create a project | Project Manager | Yes (Project.Active on creation) |
| **WS-PM-002** | Archive a project | Project Manager | Yes (Project.Active → Archived) |
| **WS-PM-003** | Reactivate a project | Project Manager | Yes (Project.Archived → Active) |
| **WS-PM-004** | Change default review period | Project Manager | No (mutates field) |
| **WS-PM-005** | Select a spec section for a project | Project Manager | No (creates selection) |
| **WS-PM-006** | Deselect a spec section from a project | Project Manager | No (removes selection) |
| **WS-PM-007** | Add a member to a project | Project Manager | No (creates membership) |
| **WS-PM-008** | Remove a member from a project | Project Manager | No (removes membership) |
| **WS-PM-009** | Assign a reviewer to a submitted revision | Project Manager | Yes (Submitted → UnderReview) |
| **WS-PM-010** | Reassign a reviewer during review | Project Manager | No (records audit, no state change) |
| **WS-PM-011** | Set a planned Return-By date on a draft revision | Project Manager | No (stores planned date) |
| **WS-PM-012** | Override a Return-By date on a submitted revision | Project Manager | No (records audit, mutates ReturnByDate) |
| **WS-SUB-001** | Create a submittal | Submitter | Yes (Submittal.Draft on creation) |
| **WS-SUB-002** | Add a document to the current draft revision | Submitter | No (adds document) |
| **WS-SUB-003** | Remove a document from the current draft revision | Submitter | No (removes document) |
| **WS-SUB-004** | Submit the initial revision | Submitter | Yes (Draft → Submitted) |
| **WS-SUB-005** | Create and submit a subsequent revision | Submitter | Yes (RevisionRequired → Submitted) |
| **WS-SUB-006** | Acknowledge an Approved as Noted decision | Submitter | Yes (AwaitingAcknowledgement → Closed) |
| **WS-SUB-007** | Withdraw a draft submittal | Submitter | Yes (Draft → Withdrawn) |
| **WS-SUB-008** | Abandon a submittal in Revision Required | Submitter | Yes (RevisionRequired → Abandoned) |
| **WS-REV-001** | Record an Approved decision | Technical Reviewer | Yes (UnderReview → Approved) |
| **WS-REV-002** | Record an Approved as Noted decision | Technical Reviewer | Yes (UnderReview → AwaitingAcknowledgement) |
| **WS-REV-003** | Record a Revise and Resubmit decision | Technical Reviewer | Yes (UnderReview → RevisionRequired) |
| **WS-REV-004** | Record a Rejected decision | Technical Reviewer | Yes (UnderReview → Rejected) |
| **WS-QRY-001** | View the dashboard | All roles | No |
| **WS-QRY-002** | Search and filter submittals | All roles | No |
| **WS-QRY-003** | View submittal details and revision history | All roles with access | No |
| **WS-QRY-004** | View submittal audit trail | All roles with access | No |
| **WS-QRY-005** | View project list and details | All roles with access | No |
| **WS-QRY-006** | View user list | System Administrator | No |
| **WS-AUTH-001** | Sign in / sign out | All roles | No |
| **WS-AUTH-002** | Change own password | All roles | No |

**Total:** 38 scenarios (12 System Administrator, 12 Project Manager, 8 Submitter, 4 Technical Reviewer, 6 Query, 2 Cross-cutting).

---

## 10. Conclusion

This document defines every business scenario Submittal Tracker supports. Each scenario is a user intent with a technical contract: a named actor, explicit preconditions, a specific domain method invocation, a defined exception taxonomy, and a traceable reference back to the Domain Model rules that enforce it.

Three properties make this catalog complete:

1. **Coverage.** Every state transition in Domain Model §6.4 is produced by exactly one scenario (T1 = WS-SUB-004, T2 = WS-SUB-007, T3 = WS-PM-009, T4–T7 = WS-REV-001 through WS-REV-004, T8 = WS-SUB-006, T9 = WS-SUB-005, T10 = WS-SUB-008). Every CROSS rule has at least one scenario that exercises it. Every INV rule is enforced by the domain method that the scenario invokes. There is no business operation the system supports that is not in this catalog.

2. **Traceability.** Each scenario names the domain method it calls (`Submittal.SubmitRevision`, `Review.RecordDecision`, etc.), the specific invariant or cross-aggregate rule it must satisfy, and the domain exception it throws on failure. This makes each scenario a testable specification — a test for WS-SUB-004 is a test that asserts the exact precondition checks and state transition this document describes.

3. **Boundary clarity.** Query scenarios ([§6](#6-query-and-read-scenarios)) do not change state and do not load entities. Mutation scenarios ([§2](#2-system-administrator-scenarios)–[§5](#5-technical-reviewer-scenarios)) load the aggregate, invoke the domain method, and let the domain enforce its invariants. The boundary is not implicit — it is a structural property of the scenario list.

Scenarios requiring a domain method call go through the aggregate root (per ADR-0017): `Submittal` for anything touching revisions, reviews, acknowledgements, audit records, or submittal status; `Project` for anything touching spec-section selections or memberships. Scenarios on standalone entities (User, SpecSection, ResponsibleCompany) go through the entity's own methods.

The document is intentionally business-focused. It does not describe layers, DI registration, EF configuration, or persistence mechanics — those belong in the technical design documents this document references. It describes what the business supports, backed by the exact contracts the domain exposes. A developer implementing a scenario, a QA engineer writing a test, and a reviewer verifying completeness all work from the same specification: the scenario's preconditions, its main flow, its exception flows, and the rules it must enforce.

---

**End of document.**
