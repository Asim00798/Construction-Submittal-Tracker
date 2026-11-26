# Construction Submittal Tracker
## Technical Requirements Document (TRD)

---

## Document Information

| Field | Details |
|---|---|
| **Project** | Construction Submittal Tracker |
| **Document Type** | Technical Requirements Document |
| **Version** | 1.3 |
| **Status** | Initial Specification (aligned with Business Model v1.9) |
| **Target Platform** | Web Application |
| **Target Framework** | .NET 8 LTS |
| **Database** | Microsoft SQL Server |

---

## 1. Introduction

### 1.1 Purpose

This document defines the technical requirements and constraints for developing Submittal Tracker.

It establishes the technical capabilities, platform requirements, security expectations, data requirements, operational requirements, and quality attributes that the solution must satisfy.

It serves as a reference for development, technical validation, and acceptance.

### 1.2 System Overview

Submittal Tracker is a web-based construction submittal management application.

It enables the tenant organization's staff to manage technical document submissions, monitor their review progress, record review decisions, and maintain revision history.

The application provides a centralized system for managing submittal information throughout its lifecycle. External participants (subcontractors, suppliers, architects, engineers, owners) are represented as data records and interact with the system indirectly through the tenant's internal team.

### 1.3 Project Scope

The first version will provide:

- Project management.
- Responsible company management.
- Specification section catalog management.
- User authentication with a single role per user (Submitter, Project Manager, Technical Reviewer, System Administrator).
- Submittal creation and management.
- Submittal categorization.
- Submission and review workflows.
- Revision history.
- Review decisions and comments.
- Reviewer assignment.
- Acknowledgement of Approved as Noted decisions.
- Withdrawal and abandonment.
- Technical document uploading and downloading.
- Preservation of documents across revisions.
- Due-date tracking and Return-By rules.
- Overdue identification and in-application reminders.
- Search, filtering, and pagination.
- Dashboard statistics.

The first version is intended to be a focused web application rather than a comprehensive construction management platform.

---

## 2. Technical Platform Requirements

### 2.1 Application Platform

The application shall:

- Be developed using C#.
- Use .NET 8 LTS.
- Use ASP.NET Core MVC as its web application framework.
- Use Razor Views for server-rendered user interfaces.
- Support modern desktop web browsers.
- Use responsive web design to support different screen sizes.

### 2.2 Database Platform

The application shall:

- Use Microsoft SQL Server as its relational database.
- Persist application data in a structured relational format.
- Enforce appropriate data integrity constraints.
- Maintain referential integrity between related records.
- Support database transactions for operations requiring atomicity.

### 2.3 Data Access Technology

The application shall use Entity Framework Core for relational database access.

The data access solution must support:

- CRUD operations.
- Asynchronous database operations.
- Database transactions.
- Schema migrations.
- Relational constraints.
- Optimistic concurrency handling.

### 2.4 Authentication Technology

The application shall use ASP.NET Core Identity for user authentication and account management.

The authentication system must support:

- User account creation by authorized administrators.
- User login and logout.
- Password hashing and secure credential storage.
- Authentication state management.
- Account activation and deactivation.

---

## 3. Functional Technical Requirements

This section defines the system capabilities that must be supported from a technical perspective. It aligns with the finalized Business Model Understanding Document (v1.9), which establishes the tenant-only access model, single-role-per-user model, the full submittal lifecycle, acknowledgement as a closure gate, voluntary termination paths, document management scope, and Return-By rules.

### 3.1 Authentication, Roles, and Access

- **TR-FR-001:** The system shall authenticate users before granting access to protected application functionality.
- **TR-FR-002:** The system shall support exactly four application roles: Submitter, Project Manager, Technical Reviewer, and System Administrator.
- **TR-FR-003:** Each user shall hold exactly one role.
- **TR-FR-004:** The system shall restrict administrative functionality to users with the System Administrator role.
- **TR-FR-005:** The system shall restrict submittal creation, submission, revision creation, and acknowledgement to users with the Submitter role.
- **TR-FR-006:** The system shall restrict review decisions to the Technical Reviewer assigned to the revision being reviewed.
- **TR-FR-007:** The system shall restrict project creation, project management, specification section selection, reviewer assignment, and project membership changes to users with the Project Manager role.
- **TR-FR-008:** The system shall grant access to project data only to users who are members of the project.
- **TR-FR-009:** The system shall limit a Technical Reviewer's access to submittals to those assigned to them within projects of which they are members.

### 3.2 User Provisioning

- **TR-FR-010:** The system shall allow the System Administrator to create user accounts by supplying email, display name, role, and an initial password.
- **TR-FR-011:** The system shall not support self-registration, invitation flows, or account creation by any role other than System Administrator.
- **TR-FR-012:** The system shall allow authenticated users to change their own password after first login.
- **TR-FR-013:** The system shall allow the System Administrator to deactivate user accounts and reset passwords.
- **TR-FR-014:** Deactivating a user shall prevent login without deleting the user's historical actions or audit records.
- **TR-FR-015:** The system shall allow Project Managers to add existing provisioned users to project teams as project members.

### 3.3 Project Management

- **TR-FR-016:** The system shall allow Project Managers to create and manage projects.
- **TR-FR-017:** The system shall support active and archived project states.
- **TR-FR-018:** The system shall prevent the creation of new submittals under archived projects.
- **TR-FR-019:** The system shall allow Project Managers to define a project-level default review period expressed in calendar days.

### 3.4 Responsible Company Management

- **TR-FR-020:** The system shall allow the System Administrator to create and manage Responsible Company records.
- **TR-FR-021:** A Responsible Company record may represent any organization whose work or product a submittal concerns, including the tenant organization itself when work is self-performed.
- **TR-FR-022:** The system shall not create or associate user accounts with Responsible Company records. External parties (subcontractors, suppliers, architects, engineers, owners) shall be represented as data only.

### 3.5 Specification Section Management

- **TR-FR-023:** The system shall allow the System Administrator to maintain a tenant-wide catalog of specification sections (CSI codes and titles).
- **TR-FR-024:** The system shall allow Project Managers to select a subset of the tenant catalog as applicable to each project.
- **TR-FR-025:** The system shall require each submittal to reference a specification section selected for its project.
- **TR-FR-026:** The system shall prevent deletion of specification sections referenced by existing submittals; such sections may be archived.

### 3.6 Submittal Registration

- **TR-FR-027:** The system shall allow Submitters to create, view, and manage submittal records. Project Managers shall be able to view submittal records in projects they are members of.
- **TR-FR-028:** Each submittal shall be associated with an existing project, a Responsible Company, and a specification section applicable to the project.
- **TR-FR-029:** The system shall support submittal categorization by type (e.g., Shop Drawing, Product Data, Sample, Mockup, O&M Manual, Warranty, Certification).
- **TR-FR-030:** The system shall generate a unique submittal number within its associated project, following the format `<SpecSectionCode>-<sequence>`.
- **TR-FR-031:** The submittal number shall remain fixed across all revisions of the submittal.

### 3.7 Submittal Submission

- **TR-FR-032:** The system shall allow the Submitter to submit a submittal for review.
- **TR-FR-033:** The system shall require at least one document to be uploaded and associated with each revision before submission, per §4.4.
- **TR-FR-034:** The system shall compute and store the revision's Return-By date at submission per §3.13.
- **TR-FR-035:** The system shall record the submission timestamp and the submitting user for each revision.
- **TR-FR-036:** The system shall prevent editing of a revision's submitted content after submission, except for Project Manager Return-By date overrides per §3.13.
- **TR-FR-037:** On submission of a new revision, the system shall transition the submittal to the Submitted status pending reviewer assignment.

### 3.8 Reviewer Assignment

- **TR-FR-038:** The system shall allow the Project Manager to assign a Technical Reviewer to a submitted revision.
- **TR-FR-039:** For a new revision of an existing submittal, the system shall offer the previous revision's reviewer as the default suggestion.
- **TR-FR-040:** The system shall require the Project Manager to explicitly confirm the reviewer for every new revision before it enters review.
- **TR-FR-041:** The system shall restrict reviewer assignment to users with the Technical Reviewer role who are project members.
- **TR-FR-042:** The system shall allow the Project Manager to reassign the reviewer while the revision is Under Review, recording the prior and new reviewer.

### 3.9 Technical Review and Decision

- **TR-FR-043:** The system shall allow the assigned Technical Reviewer to record one of four decisions on a revision: Approved, Approved as Noted, Revise and Resubmit, Rejected.
- **TR-FR-044:** The system shall allow the reviewer to record comments associated with the decision.
- **TR-FR-045:** The system shall require comments for Revise and Resubmit and Rejected decisions; comments shall be optional for Approved and Approved as Noted.
- **TR-FR-046:** The system shall record the reviewer identity, decision, and timestamp.
- **TR-FR-047:** The system shall preserve previous review decisions and comments unchanged across subsequent revisions of the same submittal.

### 3.10 Revision Management

- **TR-FR-048:** On a Revise and Resubmit decision, the system shall transition the submittal to Revision Required.
- **TR-FR-049:** The system shall keep the submittal in Revision Required until the submitter submits revision N+1.
- **TR-FR-050:** The system shall allow the Submitter to create and submit a new revision (N+1) only when the current revision has a Revise and Resubmit decision. The new revision shall be created atomically in Submitted status with at least one document (per TR-FR-033). No draft state exists for N+1 — the Submittal remains in Revision Required until N+1 is submitted. Rejected is terminal and does not permit a new revision.
- **TR-FR-051:** Each revision shall carry its own submission date, Return-By date, assigned reviewer, decision, comments, and documents, preserved independently.
- **TR-FR-052:** The system shall preserve all previous revisions and their review history and documents unchanged.
- **TR-FR-053:** The system shall associate each review record with the specific revision it evaluated.
- **TR-FR-054:** The system shall treat Draft as a revision-level state that applies only to a submittal's initial revision before its first submission.
- **TR-FR-055:** The system shall prevent the submittal from returning to Draft after its first submission; subsequent revisions shall be prepared while the submittal remains in Revision Required.

### 3.11 Acknowledgement

- **TR-FR-056:** The system shall allow the Submitter to acknowledge an Approved as Noted decision.
- **TR-FR-057:** The system shall transition the submittal from Awaiting Acknowledgement to Closed on acknowledgement.
- **TR-FR-058:** The system shall record the acknowledging user, timestamp, the revision being acknowledged, and the reviewer's comments acknowledged.
- **TR-FR-059:** The system shall record acknowledgement as performed by the internal Submitter on behalf of the Responsible Company; acknowledgement does not represent a contractual signature and does not bind the Responsible Company.
- **TR-FR-060:** The system shall not require acknowledgement for Approved, Revise and Resubmit, or Rejected decisions.
- **TR-FR-061:** The system shall issue in-application reminders to the Submitter for submittals remaining in Awaiting Acknowledgement per a configurable business policy, and shall identify such submittals as candidates for escalation to the Project Manager. External delivery channels (email, push) are deferred beyond version 1 per §7.1 and §10.1.

### 3.12 Withdrawal and Abandonment

- **TR-FR-062:** The system shall allow the Submitter to withdraw a submittal whose initial revision has not yet been submitted, transitioning it to the Withdrawn terminal status.
- **TR-FR-063:** The system shall allow the Submitter to abandon a submittal in Revision Required, transitioning it to the Abandoned terminal status.
- **TR-FR-064:** The system shall record the actor, timestamp, and reason for withdrawal and abandonment.
- **TR-FR-065:** Withdrawn and Abandoned submittals shall not re-enter the review cycle; replacement requires a new submittal.

### 3.13 Return-By Date Management

- **TR-FR-066:** The system shall compute a revision's Return-By date as `SubmissionDate + Project.DefaultReviewPeriodDays`, with the submission date as day zero.
- **TR-FR-067:** The system shall store the computed Return-By date on the revision and shall not retroactively recalculate it if the project default review period changes.
- **TR-FR-068:** The system shall allow the Project Manager to set a planned Return-By date on a revision before submission, which shall override the computed date on submission.
- **TR-FR-069:** The system shall allow the Project Manager to override the Return-By date of a submitted revision while its review is still pending.
- **TR-FR-070:** The system shall preserve the prior Return-By value, the new value, the user making the change, and the timestamp for every override.

### 3.14 Overdue Identification and Reminders

- **TR-FR-071:** The system shall identify a submittal revision as overdue when its review cycle is pending (no decision recorded) and the current date is past that revision's Return-By date.
- **TR-FR-072:** The system shall stop considering a revision overdue once its decision is recorded, regardless of when the decision was made.
- **TR-FR-073:** The system shall expose overdue status through dashboards, listings, and filters.
- **TR-FR-074:** The system shall issue in-application reminders to the assigned reviewer and to project managers for submittals approaching or past their Return-By date. Reminders shall be issued both before the Return-By date and while the revision is overdue, and shall cease once the revision's decision is recorded. External delivery channels (email, push) are deferred beyond version 1 per §7.1 and §10.1.

### 3.15 Monitoring, Search, and Pagination

- **TR-FR-075:** The system shall provide dashboard statistics for monitoring submittal progress, including counts by status, overdue items, and items requiring the current user's action.
- **TR-FR-076:** The system shall support searching and filtering submittals by project, specification section, status, responsible company, reviewer, due-date range, and overdue flag.
- **TR-FR-077:** The system shall support server-side pagination for submittal listings.

### 3.16 Workflow Statuses

- **TR-FR-078:** The system shall support the following submittal statuses: Draft, Submitted, Under Review, Approved, Awaiting Acknowledgement, Closed, Revision Required, Rejected, Withdrawn, Abandoned. Draft applies as a submittal status only while the initial revision is unsubmitted (per TR-FR-054); once the submittal's first revision is submitted, the Draft status is no longer reachable.
- **TR-FR-079:** The system shall treat Approved, Closed, Rejected, Withdrawn, and Abandoned as terminal statuses that do not transition to other statuses.
- **TR-FR-080:** The submittal's status shall reflect its current overall lifecycle position, driven by its latest revision and any pending acknowledgement, while each revision retains its own historical decision and comments independently.

---

## 4. Data Requirements

### 4.1 Data Persistence

- **TR-DR-001:** Application data shall be persisted in SQL Server.
- **TR-DR-002:** The system shall maintain data integrity through appropriate database constraints and validation.
- **TR-DR-003:** Relationships between related records shall maintain referential integrity.
- **TR-DR-004:** Records containing historical business information shall not be silently overwritten or deleted when historical preservation is required.

### 4.2 Data Consistency

- **TR-DR-005:** Operations involving multiple related data changes shall use appropriate database transaction boundaries.
- **TR-DR-006:** The system shall prevent duplicate submittal numbers within the same project.
- **TR-DR-007:** The system shall prevent invalid relationships between projects, responsible companies, users, submittals, revisions, and reviews.
- **TR-DR-008:** The system shall handle concurrent modifications to shared records without silently overwriting another user's changes.

### 4.3 Data Validation

- **TR-DR-009:** The system shall validate incoming data on the server.
- **TR-DR-010:** The system shall enforce required-field and format constraints.
- **TR-DR-011:** The system shall reject invalid data before persisting it.

### 4.4 Document Management

For version 1:

- The system shall support uploading files associated with a submittal revision.
- The system shall support downloading previously uploaded documents associated with a submittal revision.
- Uploaded files shall be preserved per revision and shall not be overwritten when a new revision is submitted.
- Uploaded files shall be stored outside the web root, or in an equivalent non-public storage location.
- File storage shall be abstracted so that the backing store (local filesystem, database, or equivalent) can be changed without altering business logic.
- Documents from previous revisions shall remain accessible to authorized project members.

---

## 5. Security Requirements

### 5.1 Authentication

- **TR-SR-001:** Protected application resources shall require authentication.
- **TR-SR-002:** Passwords shall be stored using secure password hashing mechanisms provided by the authentication framework.
- **TR-SR-003:** Authentication credentials and secrets shall not be stored in source control.

### 5.2 Authorization

- **TR-SR-004:** The system shall enforce authorization on the server side.
- **TR-SR-005:** Users shall only access projects they are members of. Reviewer users shall only access submittals assigned to them within those projects.
- **TR-SR-006:** Users shall not be able to gain additional privileges by manipulating request parameters or URLs.
- **TR-SR-007:** Authorization checks shall be applied to both read and write operations.

### 5.3 Application Security

- **TR-SR-008:** State-changing HTTP requests shall be protected against Cross-Site Request Forgery (CSRF).
- **TR-SR-009:** User-provided output shall be handled safely to mitigate Cross-Site Scripting (XSS).
- **TR-SR-010:** Database access shall use parameterized operations through the data access framework.
- **TR-SR-011:** Sensitive information shall not be exposed through application error messages or logs.
- **TR-SR-012:** Production configuration shall use secure handling of connection strings, credentials, and other secrets.

---

## 6. Non-Functional Requirements

### 6.1 Performance

- **TR-NFR-001:** The application shall support asynchronous database operations where appropriate.
- **TR-NFR-002:** Database queries shall retrieve only the data required by the requested operation.
- **TR-NFR-003:** Listing and search operations shall use server-side pagination.
- **TR-NFR-004:** Frequently queried fields and relationships shall be evaluated for appropriate database indexing.
- **TR-NFR-005:** The application shall avoid unnecessary database queries and excessive data loading.
- **TR-NFR-006:** Normal application operations should provide acceptable response times under the expected workload. Specific performance targets shall be established and validated through performance testing when realistic workload assumptions are available.

### 6.2 Reliability and Consistency

- **TR-NFR-007:** The application shall preserve data consistency during normal operations and expected failure scenarios.
- **TR-NFR-008:** Failed operations shall not leave partially persisted business data when atomicity is required.
- **TR-NFR-009:** Concurrent modifications shall be detected and handled appropriately.
- **TR-NFR-010:** The application shall provide meaningful error handling rather than exposing unhandled technical exceptions to users.

### 6.3 Maintainability

- **TR-NFR-011:** The application shall follow consistent coding conventions and naming practices.
- **TR-NFR-012:** The codebase shall support separation of responsibilities and maintainable components.
- **TR-NFR-013:** Business rules shall be implemented in a manner that allows them to be tested independently of external infrastructure where practical.
- **TR-NFR-014:** Configuration shall be separated from application source code.
- **TR-NFR-015:** Database schema changes shall be managed through version-controlled migrations.

### 6.4 Usability

- **TR-NFR-016:** The user interface shall provide clear validation feedback.
- **TR-NFR-017:** The application shall display submittal statuses and review decisions consistently.
- **TR-NFR-018:** Users shall be able to identify important submittal information without navigating through unnecessary screens.
- **TR-NFR-019:** The interface shall provide clear feedback for successful and unsuccessful operations.

---

## 7. Integration Requirements

### 7.1 External Integrations

The first version shall operate without mandatory external business-system integrations.

The following are excluded from version 1:

- External construction management platforms.
- Third-party document management systems.
- Email delivery services.
- External notification providers.
- Payment services.
- External APIs.

### 7.2 Internal Interfaces

The application shall provide appropriate internal boundaries between its presentation, business, and persistence responsibilities.

Specific architectural boundaries and dependency rules are defined in the Software Architecture Document rather than this TRD.

---

## 8. Operational Requirements

### 8.1 Configuration

- **TR-OR-001:** The application shall support environment-specific configuration.
- **TR-OR-002:** Sensitive configuration values shall be supplied through secure configuration mechanisms.
- **TR-OR-003:** Development and production environments shall use appropriate environment-specific settings.

### 8.2 Logging and Error Handling

- **TR-OR-004:** The application shall provide structured application logging.
- **TR-OR-005:** Important application failures shall be logged with sufficient diagnostic context.
- **TR-OR-006:** Logs shall not contain passwords, authentication secrets, or other sensitive credentials.
- **TR-OR-007:** Application errors shall be presented to users without exposing internal implementation details.

### 8.3 Database Deployment

- **TR-OR-008:** Database schema changes shall be deployable through managed migrations.
- **TR-OR-009:** Database configuration shall support the target deployment environment.
- **TR-OR-010:** Database backup and recovery procedures shall be considered before production deployment.

### 8.4 Deployment

- **TR-OR-011:** The application shall be deployable to a supported hosting environment capable of running ASP.NET Core applications.
- **TR-OR-012:** Deployment shall support environment-specific configuration and database connectivity.

> **Note:** Containerization is optional and is not a mandatory requirement for the first version.

---

## 9. Testing and Verification Requirements

This section defines what must be verified, not the detailed test strategy or implementation.

- **TR-VR-001:** The application shall have automated tests covering critical business behavior.
- **TR-VR-002:** The application shall have tests verifying important data persistence and database interactions.
- **TR-VR-003:** Authentication and authorization restrictions shall be verified.
- **TR-VR-004:** Project membership isolation and reviewer assignment isolation shall be verified.
- **TR-VR-005:** Submittal lifecycle rules, including terminal statuses, acknowledgement gate, and withdrawal/abandonment paths, shall be verified.
- **TR-VR-006:** Revision and review history preservation, including document preservation per revision, shall be verified.
- **TR-VR-007:** Concurrent modification handling shall be verified.
- **TR-VR-008:** Critical validation and failure scenarios shall be tested.

The detailed testing approach, test environments, test cases, and coverage objectives shall be documented separately in the Test Strategy and Test Plan.

---

## 10. Scope Exclusions and Technical Constraints

### 10.1 Version 1 Exclusions

The following capabilities are explicitly excluded:

- Email and push notifications.
- Background job processing.
- External API integrations.
- Multi-tenancy.
- Complex role-based permission matrices.
- Multi-role users (each user holds exactly one role).
- Advanced approval hierarchies.
- Electronic signatures.
- Financial management.
- Inventory management.
- Construction scheduling.
- Advanced reporting and export functionality.
- Dedicated mobile application.
- External portal access for subcontractors, suppliers, or other external parties.
- General-purpose document management unrelated to submittals.
- Company-wide document repositories.
- Document collaboration, live editing, or co-authoring.
- Document markup and annotation tools.
- Contractual dispute, appeal, or reconsideration workflows.
- Proof of onward communication from the internal team to the external responsible company.

### 10.2 Technical Constraints

The first version shall use:

| Area | Technology / Constraint |
|---|---|
| Programming language | C# |
| Runtime | .NET 8 LTS |
| Web framework | ASP.NET Core MVC |
| UI rendering | Razor Views |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Frontend styling | Bootstrap 5 |
| Automated testing | xUnit |
| Application type | Server-rendered web application |

> The selected technologies establish the initial implementation constraints. Any future changes should be evaluated and documented through the project's technical decision process.

---

## 11. Requirements Acceptance Criteria

The technical requirements shall be considered sufficiently implemented when:

1. The application runs on the specified .NET platform.
2. The application connects successfully to SQL Server.
3. Users can authenticate and access authorized functionality.
4. Users cannot access projects they are not members of. Reviewer users cannot access submittals not assigned to them.
5. Projects and responsible companies can be managed.
6. Submittals can be created, submitted, reviewed, and tracked.
7. Review decisions and revision history are preserved, including revision-level decisions and comments across the full submittal lifecycle.
8. Documents can be uploaded, downloaded, and remain accessible across all revisions of a submittal.
9. Invalid data and invalid workflow operations (including attempts to enter Draft after first submission, transition Rejected to another state, or close an Approved as Noted submittal without acknowledgement) are rejected.
10. Concurrent modifications are handled safely.
11. Search, filtering, and pagination work correctly.
12. Critical business and technical behavior is covered by automated tests.
13. The application can be configured and deployed to a supported hosting environment.

---

## 12. Document Boundaries

This TRD defines technical requirements and constraints. It does not prescribe the complete internal implementation.

The following documents provide the detailed specifications for related areas:

| Document | Responsibility |
|---|---|
| Business Model Document | Business operation and value model |
| Business Understanding Document | Business problem, stakeholders, and objectives |
| Requirements Specification | Detailed functional and non-functional software requirements |
| Domain Model Document | Domain concepts, relationships, and business rules |
| Software Architecture Document | Architectural structure, layers, boundaries, and dependencies |
| Architecture Decision Records | Rationale behind significant technical decisions |
| Technical Design Document | Detailed implementation design |
| Test Strategy | Testing levels, approach, and verification methods |
| Deployment and Operations Document | Deployment, monitoring, backup, and operational procedures |

---

## 13. Conclusion

This document establishes the technical requirements for Submittal Tracker version 1.

It defines the required platform, technical capabilities, data expectations, security requirements, quality attributes, operational expectations, and implementation constraints.

The document serves as a technical requirements baseline. Detailed architecture, domain design, implementation mechanisms, and testing procedures shall be maintained in their respective documentation artifacts.

---

*End of document.*
