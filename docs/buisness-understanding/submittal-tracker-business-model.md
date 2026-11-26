# CONSTRUCTION SUBMITTAL TRACKER

## Business Model Understanding Document

---

## DOCUMENT INFORMATION

| Document Information | Details |
|---|---|
| **Document Type** | Business Understanding |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.9 |
| **Status** | Finalized Business Model |

---

## TABLE OF CONTENTS

1. [Executive Summary](#1-executive-summary)
2. [Business Context](#2-business-context)
   - [2.1 Industry](#21-industry)
   - [2.2 Business Environment](#22-business-environment)
3. [Business Model Overview](#3-business-model-overview)
4. [Business Problem](#4-business-problem)
   - [4.1 Problem Description](#41-problem-description)
   - [4.2 Problem Statement](#42-problem-statement)
5. [Business Value Proposition](#5-business-value-proposition)
   - [5.1 Value for the Construction Team and Its Contractors](#51-value-for-the-construction-team-and-its-contractors)
   - [5.2 Value for Project Managers](#52-value-for-project-managers)
   - [5.3 Value for Technical Reviewers](#53-value-for-technical-reviewers)
   - [5.4 Organizational Value](#54-organizational-value)
6. [Business Participants and Stakeholders](#6-business-participants-and-stakeholders)
7. [Business User Roles](#7-business-user-roles)
   - [7.1 Submitter](#71-submitter)
   - [7.2 Project Manager](#72-project-manager)
   - [7.3 Technical Reviewer](#73-technical-reviewer)
   - [7.4 System Administrator](#74-system-administrator)
8. [Core Business Process: Submittal Management](#8-core-business-process-submittal-management)
   - [8.1 Process Description](#81-process-description)
   - [8.2 Business Workflow](#82-business-workflow)
   - [8.3 Workflow Representation](#83-workflow-representation)
   - [8.4 Status Reference](#84-status-reference)
   - [8.5 Distinction Between Revise and Resubmit and Rejected](#85-distinction-between-revise-and-resubmit-and-rejected)
   - [8.6 Acknowledgement](#86-acknowledgement)
   - [8.7 Withdrawal and Abandonment](#87-withdrawal-and-abandonment)
9. [Business Entities, Concepts, and Roles](#9-business-entities-concepts-and-roles)
10. [Business Objectives](#10-business-objectives)
11. [Business Operating Model](#11-business-operating-model)
    - [11.1 Organizational Relationships](#111-organizational-relationships)
    - [11.2 Information Flow](#112-information-flow)
    - [11.3 User Provisioning](#113-user-provisioning)
12. [Business Scope and Boundaries](#12-business-scope-and-boundaries)
    - [12.1 Included Business Activities](#121-included-business-activities)
    - [12.2 Excluded Business Activities](#122-excluded-business-activities)
13. [Business Assumptions and Constraints](#13-business-assumptions-and-constraints)
    - [13.1 Assumptions](#131-assumptions)
    - [13.2 Constraints](#132-constraints)
14. [Business Success Indicators](#14-business-success-indicators)
15. [Conclusion](#15-conclusion)

---

## 1. EXECUTIVE SUMMARY

**Submittal Tracker** is a construction document and submittal management application designed to support the technical document approval process within construction projects.

In construction projects, contractors must submit technical documentation for review and approval before certain materials, products, or construction activities can proceed.

These submissions may include:

- Shop drawings.
- Product data.
- Material specifications.
- Material samples.
- Mockups.
- Technical documentation.

The submittal process involves multiple participants, including contractors, project managers, and technical reviewers.

Submittal Tracker provides a centralized platform for managing this process, tracking submission statuses, recording review decisions, maintaining revision history, and identifying overdue submissions.

The application supports the operational coordination and information management activities associated with construction submittals.

In this deployment, the application is operated by a single tenant organization's own staff. External participants — subcontractors, suppliers, architects, and engineers — participate in the process as business entities recorded in the system, and interact with it indirectly through the tenant's internal team.

---

## 2. BUSINESS CONTEXT

### 2.1 Industry

The application operates within the construction industry, specifically the area of construction project management and technical document control.

Construction projects involve coordination between multiple organizations and professional roles.

Typical participants include:

- Project owners.
- General contractors.
- Subcontractors.
- Consultants.
- Architects.
- Engineers.
- Suppliers.
- Project managers.

These participants exchange technical information and documentation throughout the project lifecycle.

### 2.2 Business Environment

A construction project typically requires contractors to submit technical documentation for evaluation.

For example, before installing a particular material, a contractor may need to submit its product specifications and supporting technical documentation for approval.

The responsible reviewer evaluates the submission against applicable project specifications and requirements.

The reviewer then records a decision, potentially requiring the contractor to revise and resubmit the documentation.

This process generates information that must be maintained and tracked throughout the project.

---

## 3. BUSINESS MODEL OVERVIEW

Submittal management is one operational activity within the broader construction project delivery model. Construction projects are delivered by multiple organizations — general contractors, subcontractors, consultants, and suppliers — coordinating planning, procurement, execution, quality control, and technical review activities under contractual agreements with property owners and project clients. Within this environment, Submittal Tracker supports one specific activity: the management of technical submittals, from preparation and submission through review, revision, and approval. It does not attempt to replace or replicate the broader project delivery model.

---

## 4. BUSINESS PROBLEM

### 4.1 Problem Description

Construction submittals involve exchanging technical documents between contractors and project review teams.

When this process relies on disconnected emails, spreadsheets, and manually maintained records, several operational difficulties can arise:

- Submission information is distributed across multiple locations.
- Review progress is difficult to monitor.
- Contractors may struggle to identify the current status of their submissions.
- Previous revisions and review decisions may be difficult to trace.
- Project managers may have limited visibility into overdue submissions.
- Communication between participants requires additional administrative effort.

These problems reduce the visibility and efficiency of the submittal management process.

### 4.2 Problem Statement

Construction project teams need a reliable way to coordinate and track technical submittals throughout their review lifecycle.

When submission records, review decisions, deadlines, and revision history are maintained through disconnected tools, it becomes difficult to maintain centralized visibility and traceability.

A centralized submittal management solution can improve information organization, workflow visibility, and coordination between contractors and project teams.

---

## 5. BUSINESS VALUE PROPOSITION

Submittal Tracker provides a centralized environment for managing construction submittals.

Its value comes from improving how submission information is organized, accessed, and tracked.

### 5.1 Value for the Construction Team and Its Contractors

- Contractors' technical documentation is submitted, tracked, and decided through a single centralized channel.
- Contractors receive clearer, more timely feedback on their submissions and review decisions.
- The internal team monitors submission status on the contractor's behalf and communicates it through one channel.
- Revision history of every contractor submission is preserved and traceable.
- Submissions requiring further action are identified promptly, reducing administrative chasing of status.

### 5.2 Value for Project Managers

- Monitor submittal progress across projects.
- Identify overdue submissions.
- View submission statuses.
- Track responsible contractors and assigned reviewers.
- Reduce dependence on manually maintained tracking spreadsheets.

### 5.3 Value for Technical Reviewers

- Access assigned submissions.
- Review submitted information.
- Record review decisions.
- Provide comments and revision instructions.
- Maintain a history of review activities.

### 5.4 Organizational Value

- Centralized submittal information.
- Improved workflow visibility.
- Better coordination between participants.
- Improved revision traceability.
- Reduced administrative tracking effort.

---

## 6. BUSINESS PARTICIPANTS AND STAKEHOLDERS

The submittal management process involves several participants.

| Participant | Business Responsibility |
|---|---|
| **Project Owner** | Represents the client or organization funding the construction project. |
| **Tenant organization** (operating as general contractor) | Coordinates construction activities and manages project execution. |
| **Subcontractor** | Performs specialized construction work and may prepare technical submissions. |
| **Supplier** | Provides materials and supporting technical documentation. |
| **Project Manager** | Coordinates project activities and monitors submittal progress. |
| **Technical Reviewer** | Evaluates technical submissions and records review decisions. |
| **Document Controller** | May coordinate document registration, distribution, and record keeping. |

Not every participant needs direct access to Submittal Tracker.

Only GC-side staff — Project Manager, Technical Reviewer, Submitter, and System Administrator — are application users. Other participants (subcontractors, suppliers, architects, engineers, owners) are represented as data records — such as Responsible Companies — and interact with the system indirectly through the internal team.

In this deployment, the Document Controller role is absorbed by existing user roles: document registration is performed by the Submitter, and distribution tracking (where relevant) is performed by the Project Manager. The Document Controller does not have a distinct user account in this deployment.

---

## 7. BUSINESS USER ROLES

Each user holds exactly one role within the tenant organization. The proposed application supports four user roles.

### 7.1 Submitter

Represents internal staff of the tenant organization who prepares and submits technical documentation on behalf of the responsible company.

**Responsibilities:**

- Prepare technical submissions on behalf of the responsible company.
- Create submittal records.
- Submit documentation for review.
- Respond to revision requests.
- Resubmit revised documentation.
- Acknowledge "Approved as Noted" decisions to close the submission.
- Withdraw a submittal before first submission, or abandon a submittal in Revision Required when the work will not proceed.
- Monitor submission progress.

### 7.2 Project Manager

Coordinates submittal activities within construction projects.

**Responsibilities:**

- Create and manage projects.
- Manage project information, including project-level selection of specification sections from the tenant catalog.
- Monitor submittal progress.
- Assign technical reviewers, including confirming the reviewer assignment for every new revision.
- Identify overdue submissions.
- Monitor contractor activity.
- Define the project's default review period and set or override submittal return-by dates.
- Manage project membership by adding existing users to project teams.

### 7.3 Technical Reviewer

Evaluates technical documentation submitted for approval.

Reviewers are internal staff of the tenant organization. External architects and engineers of record are not system users in this deployment; their evaluations are recorded in the system by the internal reviewer acting on their behalf, and their input is captured in review comments.

**Responsibilities:**

- Access assigned submissions.
- Evaluate technical information.
- Record review decisions.
- Provide review comments.
- Request revisions when necessary.

### 7.4 System Administrator

Maintains system information, user accounts, and role assignment.

**Responsibilities:**

- Create user accounts by entering email, name, role, and an initial password.
- Deactivate user accounts and reset passwords when necessary.
- Manage contractor (Responsible Company) information.
- Maintain the specification section catalog — the tenant's reference list of CSI spec sections available for use across projects.
- Maintain basic system records.

Users may change their own password at any time after first login. The system does not force a password change on first login and does not support invitation or self-registration flows.

---

## 8. CORE BUSINESS PROCESS: SUBMITTAL MANAGEMENT

### 8.1 Process Description

The submittal management process controls the submission, review, revision, and approval of technical documentation.

It ensures that relevant technical information is evaluated before the corresponding construction activity proceeds, according to the project's applicable procedures.

#### Return-By Date Rules

- Each Project defines a default review period expressed in calendar days, set by the Project Manager.
- When a submittal revision is submitted, the system computes its Return-By date as `SubmissionDate + Project.DefaultReviewPeriodDays`. The submission date is counted as day zero; the review period begins the day after submission.
- The computed Return-By date is stored on the revision at the moment of submission and does not change if the project's default review period is later modified. Changes to the project default apply only to future submissions, not to existing revisions.
- Each new revision receives its own Return-By date, computed and stored independently. Previous Return-By dates remain historically traceable and attached to the revision they belonged to.
- The Project Manager may set a planned Return-By date on a revision while it is still in draft, before submission. When the revision is submitted, the planned date overrides the computed date.
- The Project Manager may also override the Return-By date of an already-submitted revision while its review is still pending. An override preserves the prior Return-By date, the new date, the user who made the change, and the timestamp of the change, so the history of the deadline remains fully traceable.
- A submittal revision is considered **Overdue** when its review cycle is still pending (the current decision has not yet been recorded) and the current date is past that revision's Return-By date.
- Once a revision's decision has been recorded, that revision is no longer considered overdue, regardless of when the decision was made.

#### Reminders

While a revision's review cycle is pending, the business expects the system to issue reminders to the assigned reviewer and the project managers as the revision approaches or passes its Return-By date. Reminders are issued both before the Return-By date (to prevent overdue decisions) and while the revision is overdue (to prompt action), and they cease once the revision's decision is recorded. The specific reminder schedule — lead times, cadence, channels, escalation paths — is business policy to be defined in the Business Requirements Specification; the business model records only that reminders are an expected capability and that they are driven by the Return-By date.

### 8.2 Business Workflow

#### Step 1 — Preparation

The submitter prepares the required technical documentation on behalf of the responsible company. The initial revision is in Draft state while the submitter prepares it; Draft is a revision-level state, and applies only to the initial revision of a submittal (see [§8.4](#84-status-reference)).

#### Step 2 — Submission

The submitter submits the documentation for review and associates it with the relevant construction project and specification section. On submission, the revision's Return-By date is computed (or the planned override is applied) and stored.

#### Step 3 — Assignment

The project manager assigns a responsible technical reviewer. For a new revision of an existing submittal, the previous reviewer is offered as the default suggestion, but the Project Manager must confirm the assignment explicitly before the revision enters review.

#### Step 4 — Technical Review

The reviewer evaluates the submitted documentation against applicable project requirements.

#### Step 5 — Review Decision

The reviewer records one of the following decisions:

- Approved.
- Approved as Noted.
- Revise and Resubmit.
- Rejected.

#### Step 6 — Acknowledgement, Revision, or Closure

- If the decision is **Approved**, the submittal moves to the Approved status (terminal).
- If the decision is **Approved as Noted**, the submittal moves to the Awaiting Acknowledgement status. When the submitter acknowledges the reviewer's notes, the submittal moves to Closed (terminal).
- If the decision is **Revise and Resubmit**, the submittal moves to the Revision Required status. The submittal remains in Revision Required while the submitter prepares revision N+1 and until that revision is submitted. On submission of the new revision, its Return-By date is computed, and the Project Manager confirms the reviewer assignment before it enters review.
- If the decision is **Rejected**, the submittal moves to the Rejected status (terminal). Rejection is terminal: the reviewer has determined the proposed solution is fundamentally unacceptable. A rejected submittal cannot be revised. If the contractor wishes to pursue a different product or approach, a new submittal must be created.

#### Step 7 — Completion

The review process ends in one of three distinct terminal statuses:

- **Approved** — the reviewer approved the submission directly.
- **Closed** — the reviewer approved as noted, and the submitter acknowledged the notes.
- **Rejected** — the reviewer determined the submission is fundamentally unacceptable. A rejected submittal cannot be revised; if the contractor wishes to try a different approach, a new submittal is required.

Rejected is its own terminal status and does not transition into Closed. A submittal may also terminate early via Withdrawn (before first submission) or Abandoned (in Revision Required) — see [§8.7](#87-withdrawal-and-abandonment).

### 8.3 Workflow Representation

```text
                        Draft
                  (initial revision)
                        |
                        v
                 Submit Submittal  <--------------------+
                        |                               |
                        v                               |
                 Project Manager                        |
                        |                               |
                        v                               |
                 Assign Reviewer                        |
                        |                               |
                        v                               |
                 Technical Review                       |
                        |                               |
                        v                               |
                 Review Decision                        |
                        |                               |
         +--------------+--------------+------+         |
         |              |              |      |         |
         v              v              v      v         |
    Approved      Approved        Revise &  Rejected   |
                  as Noted        Resubmit     |        |
                     |               |         v        |
                     v               v       Rejected   |
                  Awaiting       Revision   (terminal)  |
              Acknowledgement    Required               |
                     |               |                  |
                     v               +------------------+
                  Closed             (Submitter creates
               (terminal)             revision N+1 and
                                      submits it)
```

Approved is a terminal state. Closed (Approved as Noted + Acknowledgement) is a terminal state. Rejected is a separate terminal state and does not transition into Closed. Revision Required is the only non-terminal decision; the submittal remains in Revision Required while the submitter prepares revision N+1, and only on submission does the new revision re-enter the workflow at Submission with its own Return-By date and a Project Manager reviewer confirmation. Draft is a revision-level state only — it exists for the initial revision before first submission and is never re-entered once the submittal has been submitted.

### 8.4 Status Reference

The statuses below describe the submittal's current overall lifecycle state, driven by its latest revision and any pending acknowledgement. Individual revisions retain their own historical outcomes (submission date, Return-By date, assigned reviewer, decision, and comments) independently of the submittal's current status.

| Status | Meaning | Ball in Court |
|---|---|---|
| **Draft** | The submittal's current revision is being prepared and has not yet been submitted. Applies to the initial revision only; after first submission, the submittal remains in Revision Required while a new revision is prepared. | Submitter |
| **Submitted** | Submitted, awaiting reviewer assignment. | Project Manager |
| **Under Review** | Reviewer assigned, review in progress. | Reviewer |
| **Approved** | Reviewer approved the submission. Terminal. | — |
| **Awaiting Acknowledgement** | Reviewer approved as noted; submitter acknowledgement pending. | Submitter |
| **Closed** | Approved as noted, acknowledged by submitter. Terminal. | — |
| **Revision Required** | Reviewer requested revisions; the next revision is owed and is being prepared or has not yet been started. Remains the submittal status until revision N+1 is submitted. | Submitter |
| **Rejected** | Reviewer determined the submission is fundamentally unacceptable. Terminal. | — |
| **Withdrawn** | Submitter withdrew the submittal before its first submission. Terminal. See [§8.7](#87-withdrawal-and-abandonment). | — |
| **Abandoned** | Submitter abandoned the submittal in Revision Required rather than preparing a new revision. Terminal. See [§8.7](#87-withdrawal-and-abandonment). | — |

### 8.5 Distinction Between Revise and Resubmit and Rejected

Revise and Resubmit and Rejected are distinct business outcomes with different workflow consequences, not points on a severity scale:

- **Revise and Resubmit** indicates the submission is correctable. The reviewer has identified deficiencies (incorrect specifications, missing information, incomplete drawings) that the contractor can address. The same submittal continues through another review cycle via a new revision, and the submittal moves to Revision Required.
- **Rejected** indicates the proposed solution itself is unacceptable (proposed material does not meet requirements, proposed product is not permitted, proposed approach is fundamentally unacceptable). No revision can rescue the submission because the underlying proposal is wrong. The submittal moves to the Rejected terminal status. If the contractor wants to proceed, they must create a new submittal for a different product or approach.

A contractor may disagree with a rejection through the project's contractual processes (RFI, dispute resolution). That is outside the application's scope. The application does not offer an appeal or reconsideration path within the submittal workflow; a rejected submittal remains in the Rejected terminal status, and a replacement must be submitted as a new submittal with a new number.

### 8.6 Acknowledgement

Acknowledgement is the internal submitter's formal confirmation that they received and understood the reviewer's notes (the Review Comments recorded on the decision; see [§9](#9-business-entities-concepts-and-roles)) on an Approved as Noted decision. It is the final step that closes the submittal.

#### Position in the Workflow

```text
Reviewer records: Approved as Noted
        ↓
Submittal status: Awaiting Acknowledgement
        ↓
Submitter acknowledges the notes
        ↓
Submittal status: Closed (terminal)
```

Without the acknowledgement, the submittal remains in Awaiting Acknowledgement — not closed, not terminal. The ball is in the submitter's court.

#### Why It Exists

Approved as Noted is a conditional approval: the reviewer is saying "You may proceed — but incorporate these corrections." The notes typically carry concrete directives, such as:

- Use 4,000 PSI concrete instead of 3,500 PSI.
- Add air entrainment per spec section 03 30 00.
- Revise the door schedule to show 90-minute fire rating, not 60.
- Submit O&M manuals within 30 days of installation.

If those notes are never formally acknowledged internally, three problems follow:

1. **Uncertain internal receipt.** An approval notification can be missed. A formal acknowledgement is a recorded act proving the internal Submitter read and understood the notes.
2. **No internal audit trail linking the review to the correction.** When the wrong concrete shows up on site six weeks later, the internal team needs to point to a record proving the reviewer's notes were formally received internally — establishing that the internal team had the information available. The application does not by itself prove that the external responsible company received the notes; that communication is the internal team's responsibility.
3. **Disputes become he-said-she-said.** "Nobody told us" is a common claim. An acknowledged review record documents that the internal Submitter received and understood the notes, and that the internal team therefore had them available for onward communication to the responsible company.

In construction, this matters because Approved as Noted authorizes work to proceed. The acknowledgement is the internal paper trail confirming that the reviewer's notes reached the submitter's desk. It is one layer of evidence in the communication chain, not the whole chain: onward communication to the external responsible company occurs outside the application's acknowledgement mechanism.

#### What It Records

| Field | Example |
|---|---|
| **Who acknowledged** | Jane Smith (Submitter) |
| **When** | 2026-03-15 14:22 UTC |
| **Which submittal revision** | Revision 1 of 03 30 00-001 |
| **What they acknowledged** | The reviewer's Review Comments on the Approved-as-Noted decision |
| **Optional note from submitter** | "Noted. Understood." |

An acknowledgement is not a negotiation, not a re-review, and not an appeal. It is a simple "received and understood" gate.

#### Internal Acknowledgement Boundary

Since external subcontractors and suppliers do not access the application directly, the acknowledgement is recorded by the internal Submitter acting on behalf of the responsible company. It confirms that the internal Submitter has received and understood the reviewer's notes. It does not independently prove that the external responsible company has received or accepted those notes. Communication with the responsible company remains the responsibility of the internal team and occurs outside the application's acknowledgement mechanism.

#### What It Is Not

- **Not a signature.** It does not bind the contractor contractually — the contract does that. It is an operational record.
- **Not approval of the notes.** The internal Submitter is not agreeing the notes are correct — only that they have been received and understood. If the team disagrees, that is a separate contractual process (RFI, dispute resolution).
- **Not required for Approved.** A plain Approved decision is terminal immediately; no acknowledgement step exists for it.
- **Not required for Revise and Resubmit or Rejected.** Those decisions move the submittal to a different state and do not close it.

#### Open Question — Acknowledgement Never Occurs

If a submitter never acknowledges, the submittal would sit in Awaiting Acknowledgement indefinitely. The business's preferred approach is to send reminders to the Submitter and escalate to the Project Manager if acknowledgement remains outstanding. The specific policy — reminder cadence, escalation timing, and whether the submittal is ever auto-closed — is deferred to the Business Requirements Specification. Auto-closing is not the preferred approach because it would weaken the internal audit trail that acknowledgement exists to provide.

#### Closure Gate — Deliberate Internal Control

The requirement to acknowledge before closing an Approved-as-Noted submittal is a deliberate internal control, not a technical limitation. Its purpose is to ensure the internal team has registered the notes and can confirm downstream communication to the responsible company. Organizations that prefer to track acknowledgement separately rather than gate closure may relax this rule in a future deployment; the business model records the gate as the intended behavior of this deployment.

### 8.7 Withdrawal and Abandonment

Two voluntary termination scenarios are recognized in the business model:

1. **Draft withdrawal.** A submittal whose initial revision is still in Draft (never submitted) may be withdrawn by the Submitter. Withdrawal closes the submittal as Withdrawn (terminal) and records the Submitter, the timestamp, and the reason. It does not require reviewer or Project Manager action.
2. **Abandonment in Revision Required.** A submittal in Revision Required may be abandoned by the Submitter instead of preparing revision N+1 — for example, when the contractor decides not to pursue the correction, when scope changes, or when the work will be re-submitted under a different approach. Abandonment closes the submittal as Abandoned (terminal) and records the Submitter, the timestamp, and the reason.

Neither Withdrawn nor Abandoned is equivalent to Rejected: Rejected reflects the reviewer's determination that the proposed solution is unacceptable; Withdrawn and Abandoned reflect the submitter's decision not to proceed. Both closure paths are recorded for audit and reporting but do not re-enter the review cycle.

If the contractor later wants to pursue the work, a new submittal is created — the abandoned or withdrawn submittal remains closed for historical record.

The specific controls — whether Project Manager approval is required to abandon, whether a reason is mandatory, and how abandonment is reported — are defined in the Business Requirements Specification.

---

## 9. BUSINESS ENTITIES, CONCEPTS, AND ROLES

This section lists the business entities, concepts, and roles that the software must support. Submitter, Reviewer, Project Manager, and System Administrator are roles (defined in [§7](#7-business-user-roles)); they are listed here because their business meaning is essential to the entity relationships described below.

| Business Concept | Description |
|---|---|
| **Project** | A construction project in which submittals are managed. |
| **Spec Section** | The CSI specification section a submittal is organized under (e.g. 03 30 00 – Cast-in-Place Concrete). Submittals are grouped and identified by spec section in field practice. |
| **Responsible Company** | An organization (subcontractor, supplier, or the tenant organization itself when work is self-performed) whose work or product a submittal concerns. Recorded as a data entity; not a system user. |
| **Submitter** (role) | An internal user who prepares and submits documentation on behalf of a responsible company. |
| **Submittal** | A technical submission requiring review. |
| **Submittal Number** | A unique business identifier assigned to each submittal within a project (e.g. 03 30 00-001). Fixed for the life of the submittal, including across all of its revisions. |
| **Revision** | A new version of previously submitted documentation. |
| **Submittal Document** | A technical file (shop drawing, product data, sample image, specification, etc.) associated with a specific submittal revision. Documents are preserved per revision and remain retrievable historically. |
| **Review** | An evaluation of a particular submittal revision. |
| **Reviewer** (role) | A person responsible for evaluating a submission. Internal staff of the tenant organization. |
| **Decision** | The outcome of a technical review. |
| **Review Comment** | Feedback recorded during a review, associated with the specific revision being reviewed. Preserved with the review for traceability. |
| **Acknowledgement** | The internal submitter's formal confirmation that they received and understood the reviewer's notes on an Approved as Noted decision (see [§8.6](#86-acknowledgement)). Acknowledgement moves the submittal from Awaiting Acknowledgement to Closed. |

### Submittal Structure

A Submittal has a stable identity (Submittal Number) and one or more Revisions. Each Revision contains one or more Submittal Documents. Each Revision is evaluated by one Review, which records one Decision plus its Review Comments. Because reviews are attached to revisions rather than directly to submittals, every decision and comment remains associated with the exact documentation it evaluated.

### Submittal Status Versus Revision Status

The submittal's overall status reflects its current lifecycle position, driven by its latest revision and any pending acknowledgement. Each revision, however, carries its own historical outcome — its submission date, Return-By date, assigned reviewer, review decision, and review comments — which is preserved independently of the submittal's current status. When a submittal progresses through multiple revisions, earlier revisions retain their recorded decisions and comments unchanged. This separation allows a submittal to show its current state while preserving the full audit trail of every revision. A Draft revision does not change the submittal's status once the submittal has been submitted for the first time: the submittal remains in Revision Required while a new revision is prepared, and only on submission of that revision does the submittal's status change.

### Return-By History

Each Revision carries its own Return-By date. When a Return-By date is overridden after submission, the prior value, the new value, the user who made the change, and the timestamp are all preserved.

### Revise and Resubmit Versus Rejected

These are distinct business outcomes, not points on a severity scale. Revise and Resubmit keeps the same submittal alive; Rejected terminates it. A rejected submission can be replaced only by a new submittal. Withdrawn and Abandoned are the submitter's voluntary termination options (see [§8.7](#87-withdrawal-and-abandonment)); neither is a reviewer decision and neither is equivalent to Rejected.

### Acknowledgement

Acknowledgement closes an Approved as Noted decision. It records that the internal Submitter has received and understood the reviewer's notes; it does not prove that the external responsible company has received or accepted those notes. It is not a signature, not approval of the notes, and not required for Approved, Revise and Resubmit, or Rejected decisions. Full definition and behavior are described in [§8.6](#86-acknowledgement).

### Future Enhancement (Not Included in the Initial Version)

A relationship between a rejected submittal and the new submittal that replaces it (`ReplacementForSubmittalId`), allowing the organization to trace which new submittal superseded a rejected one. This is not essential for the initial version.

These concepts represent the business vocabulary that the software will support.

---

## 10. BUSINESS OBJECTIVES

Submittal Tracker aims to achieve the following business objectives:

| Objective | Expected Business Outcome |
|---|---|
| **Centralize submittal information** | Reduce information fragmentation. |
| **Improve submission tracking** | Increase visibility into workflow progress. |
| **Maintain revision history** | Improve document traceability. |
| **Record review decisions** | Preserve review history and accountability. |
| **Identify overdue submissions** | Help project managers identify delays. |
| **Improve coordination** | Reduce administrative communication effort. |

These objectives describe the intended business value rather than individual software features.

---

## 11. BUSINESS OPERATING MODEL

The proposed operating model describes how participants interact with the submittal management process.

### 11.1 Organizational Relationships

- A construction project is managed by a project team.
- One or more responsible companies (subcontractors, suppliers, or the tenant itself for self-performed work) participate in the project.
- The internal submitter prepares and submits technical documentation on behalf of the responsible company.
- Project managers coordinate the submission process.
- Technical reviewers evaluate submissions.
- Review decisions are communicated back to the responsible contractor through the internal team.

### 11.2 Information Flow

The process involves exchanging information between participants.

| From | To | Information |
|---|---|---|
| Submitter (on behalf of responsible company) | Project Team | New submittal |
| Project Manager | Technical Reviewer | Assigned submission |
| Technical Reviewer | Project Team | Review decision and comments |
| Project Team | Responsible Company (via submitter) | Review outcome |
| Submitter | Project Manager | Acknowledgement of Approved as Noted |
| Submitter | Project Team | Revised submission (after Revise and Resubmit) |
| Submitter | Project Team | New submittal (after Rejected) |

Submittal Tracker acts as the centralized information management environment for these interactions.

### 11.3 User Provisioning

User access is established by the System Administrator, who creates each account with an email, name, role, and initial password. There is no self-registration and no invitation flow.

Once created, the System Administrator communicates the initial credentials to the user out-of-band. The user may change the password at any time after first login. Users are then added to project teams by the relevant Project Manager before they can act on submittals within that project.

Account deactivation is performed by the System Administrator. Prior actions and audit records remain attributed to the deactivated user.

The deployment model is single-tenant per installation: one tenant organization operates each deployment of the application. Multi-tenant SaaS operation is outside the initial scope.

---

## 12. BUSINESS SCOPE AND BOUNDARIES

The application supports a specific operational area rather than the entire construction management business.

### 12.1 Included Business Activities

- Project creation and project information management.
- Responsible company identification.
- Specification section catalog maintenance and project-level selection.
- Technical submittal registration.
- Submittal submission.
- Reviewer assignment, including confirmation for every revision.
- Technical review decisions.
- Revision tracking.
- Acknowledgement of Approved as Noted decisions by the internal Submitter.
- Withdrawal of submittals before first submission.
- Abandonment of submittals in Revision Required.
- Overdue identification and reminder capability.
- Submittal progress monitoring.
- Technical document uploading and downloading.
- Association of documents with specific submittal revisions.
- Preservation of documents across revisions.
- Access to previously submitted document versions.

### 12.2 Excluded Business Activities

The following are outside the initial business scope:

- Construction scheduling.
- Workforce management.
- Equipment management.
- Procurement and purchasing.
- Inventory management.
- Financial management.
- Contract administration.
- Site inspection management.
- Project budgeting.
- Full document management across all construction disciplines.
- General-purpose document management unrelated to submittals.
- Company-wide document repositories.
- Document collaboration, live editing, or co-authoring.
- Document markup and annotation tools (may be considered in a future version).
- Electronic signature or contractual binding of acknowledgements.
- Contractual dispute, appeal, or reconsideration workflows.
- External portal access for subcontractors, suppliers, or other external parties.
- Proof of onward communication from the internal team to the external responsible company.
- Multi-tenant SaaS operation (one tenant per installation).

These activities may interact with submittal management in a real construction organization, but they are not responsibilities of this application.

---

## 13. BUSINESS ASSUMPTIONS AND CONSTRAINTS

### 13.1 Assumptions

The proposed business model assumes:

1. Construction projects have identifiable project teams.
2. Responsible companies are associated with construction projects.
3. Technical documentation requires review before relevant work proceeds.
4. A responsible reviewer can be assigned to each submission.
5. Reviewers provide decisions and comments.
6. Submitters may need to revise and resubmit documentation based on review decisions.
7. Previous revisions and review decisions should remain traceable.
8. Only the tenant organization's staff access the system directly; external participants are represented as data records.
9. User accounts are created by the System Administrator. Self-registration is not supported.
10. Review periods are expressed in calendar days. Organizations that require working-day review periods are outside the initial scope.
11. Submitters acknowledge Approved as Noted decisions in the system to close the submittal. Acknowledgement is an internal operational record confirming that the internal Submitter received and understood the reviewer's notes; it is not a contractual signature and does not prove that the external responsible company received or accepted those notes.
12. Onward communication of the reviewer's notes to the external responsible company is the internal team's responsibility and occurs outside the application.
13. The deployment model is single-tenant: one organization per installation. Multi-tenant SaaS operation is out of scope.
14. Each user holds exactly one role. This is a deliberate simplification for this deployment. In practice, some staff may combine roles (for example, a Project Manager who also acts as a Technical Reviewer on certain submittals); if combined roles turn out to be required by the adopting organization, the operating model — and the underlying domain model — will need to accommodate them.
15. Return-By reminders are expected as a capability of the application, driven by the revision's Return-By date. The specific schedule and escalation path are business policy for the BRS.
16. The acknowledgement-before-closure gate on Approved as Noted is a deliberate internal control, not a technical limitation.

These assumptions should be validated against the actual business procedures if the application is adopted by a real construction organization.

### 13.2 Constraints

1. Each submittal belongs to a construction project.
2. Each submittal identifies a responsible company.
3. Review decisions must follow the applicable business workflow.
4. Revision history must be preserved.
5. Users access only projects they are members of. Reviewer users see only submittals assigned to them within those projects.
6. The initial application focuses exclusively on submittal management.
7. Only the System Administrator may create user accounts. Self-registration and invitation-based flows are not supported.
8. Each user holds exactly one role.
9. Submittal documents are preserved per revision and are not overwritten when a new revision is submitted.
10. A Return-By date is stored on each revision at submission and is not retroactively recalculated if the project default review period changes.
11. Return-By overrides on a submitted revision preserve the prior value, the new value, the user who made the change, and the timestamp.
12. Each new revision requires the Project Manager to confirm the reviewer assignment before it enters review.
13. A revision's recorded decision and review comments are preserved historically and are not altered by subsequent revisions of the same submittal.
14. An Approved as Noted decision requires an explicit acknowledgement by the internal Submitter before the submittal reaches the Closed terminal status.
15. Acknowledgement does not constitute a contractual signature and does not bind the submitter to compliance within the application; it records that the internal Submitter has received and understood the reviewer's notes. It does not independently prove that the external responsible company has received or accepted those notes.
16. Once a submittal has been submitted for the first time, it never returns to Draft. The Draft state applies only to the initial revision before first submission; subsequent revisions are prepared while the submittal remains in Revision Required.
17. Withdrawn and Abandoned are terminal statuses and do not re-enter the review cycle.

---

## 14. BUSINESS SUCCESS INDICATORS

The project can be evaluated using indicators such as:

| Indicator | What It Measures |
|---|---|
| **Submittal processing time** | Time between submission and review decision. |
| **Overdue submittal count** | Number of submissions whose current review cycle is past its Return-By date. |
| **Revision frequency** | How frequently submissions require revisions (Revise and Resubmit outcomes). |
| **Rejection rate** | Share of submissions rejected as fundamentally unacceptable. Distinct from revision frequency; a high rejection rate signals design or product-selection problems upstream, while a high revision frequency signals documentation quality issues. |
| **Abandonment rate** | Share of submittals closed as Abandoned. Indicates contractor disengagement or scope changes; distinguishes true re-work from silent closure. |
| **Acknowledgement turnaround time** | Time between an Approved as Noted decision and the internal Submitter's acknowledgement. |
| **Review turnaround time** | Time reviewers take to evaluate submissions. Because external A/E review occurs outside the application, this metric reflects internal transcription time — from reviewer assignment to the internal reviewer's decision recording — rather than actual external review duration. |
| **Tracking effort** | Administrative effort required to monitor submissions. |
| **Submission visibility** | Ability of participants to identify current submission status. |

These indicators provide a basis for evaluating whether the application improves the business process.

Actual performance targets should be established using business data rather than invented estimates.

---

## 15. CONCLUSION

Submittal Tracker supports the technical submittal management process within construction projects.

Its underlying business model involves multiple organizations and professionals coordinating the preparation, submission, review, revision, and approval of technical documentation.

The application provides centralized information management and workflow visibility to support these activities.

It is intentionally limited to one operational area of construction project management rather than attempting to replace a complete construction management platform.

### Core Business Concept

> Submittal Tracker helps construction project teams coordinate and track technical documentation throughout its review and approval lifecycle.

---

*End of document*
