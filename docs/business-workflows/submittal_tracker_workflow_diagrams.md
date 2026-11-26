<div align="center">

# 🏗️ Construction Submittal Tracker
## Business Workflow Scenarios — Visual Edition

**Every text workflow redrawn as a detailed, color-coded flow diagram**

`Version 1.0` · `Initial Specification` · `44 scenarios` · `6 role groups`

</div>

---

| 📄 Document Information | Details |
|---|---|
| **Document Type** | Business Workflow Scenario Catalog (visual edition) |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Source** | `Submittal_Tracker_Business_Workflow_Scenarios.md` v1.0 |
| **Aligned With** | Business Model v1.9 · TRD v1.3 · Domain Model v1.2 · Domain Design v1.0 · Application Design v1.2 · Architecture Design v2.1 · Module Design v1.2 · ADR-0011 · ADR-0017 · Workflow Reference v2.1 |
| **Precedence** | Where this document contradicts the Domain Model or Business Model, those documents win. |

> 📝 **Note on count.** The original index states *38 scenarios*, but its own breakdown (12 + 12 + 8 + 4 + 6 + 2) and index table contain **44**. This edition uses the correct total of 44.

---

## Table of Contents

1. [How to Read the Diagrams](#1-how-to-read-the-diagrams)
2. [Big Picture](#2-big-picture)
3. [System Administrator Scenarios](#3-system-administrator-scenarios)
4. [Project Manager Scenarios](#4-project-manager-scenarios)
5. [Submitter Scenarios](#5-submitter-scenarios)
6. [Technical Reviewer Scenarios](#6-technical-reviewer-scenarios)
7. [Query and Read Scenarios](#7-query-and-read-scenarios)
8. [Cross-Cutting Scenarios](#8-cross-cutting-scenarios)
9. [Scenario-to-Rule Traceability](#9-scenario-to-rule-traceability)
10. [Scenario Index](#10-scenario-index)
11. [Conclusion](#11-conclusion)

---

## 1. How to Read the Diagrams

**Purpose.** Each scenario specifies what a role does, what must hold beforehand, what the system validates, which state changes result, and which domain rules are enforced. It is business-focused but names the exact domain methods, exceptions and rules so intent can be traced to its enforcement point. Layers, architecture and persistence are out of scope (see Architecture, Application and Infrastructure Design).

**Scenario IDs** follow `WS-<ROLE>-<NNN>`:

| Prefix | Role / Group | Count |
|---|---|---|
| `WS-ADM` | 🛡️ System Administrator | 12 |
| `WS-PM` | 📐 Project Manager | 12 |
| `WS-SUB` | 📤 Submitter | 8 |
| `WS-REV` | 🔍 Technical Reviewer | 4 |
| `WS-QRY` | 📊 Query / read | 6 |
| `WS-AUTH` | 🔐 Cross-cutting authentication | 2 |

**Node legend** (every diagram flows top → bottom):

| Shape / Color | Meaning |
|---|---|
| 🟦 **Navy pill** 👤 | Actor and the trigger that starts the scenario |
| 🟨 **Amber hexagon** 📋 | Preconditions that must hold |
| ⬜ **Grey box** ⚙️ | Application-service step |
| 🟪 **Violet hexagon** 🔎 | Validation / cross-entity check / guard |
| 🟦 **Blue subroutine** 🧩 | Domain method call (entity / aggregate) |
| 🟩 **Green cylinder** 💾 | Commit / persistence |
| 🟥 **Red rounded box** ⛔ | Exception flow → exception type → HTTP status (dashed ✗ link from the failing step) |
| 🟣 **Purple pill** 🔄 | State transition (omitted when none) |
| ✅ **Green rounded box** | Postconditions |

**Template per scenario:** Actor · Preconditions · Trigger · Main Flow · Exception Flows · Postconditions · Rules Enforced · State Transitions · Related Scenarios. Rule identifiers come from Domain Model v1.2: `INV-xxx` (entity invariants), `CROSS-xxx` (cross-aggregate), `STATE-xxx` (lifecycle), `RULE-xxx` (additional).

---

## 2. Big Picture

### 2.1 Role Gating — Who Unlocks Whom

```mermaid
%%{init: {'theme':'base','themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px'}}}%%
flowchart LR
  ADM["🛡️ System Administrator<br/>users · companies · spec-section catalog"]
  PM["📐 Project Manager<br/>projects · spec selection · members<br/>assign reviewer · Return-By dates"]
  SUB["📤 Submitter<br/>create · upload · submit<br/>acknowledge · withdraw · abandon"]
  REV["🔍 Technical Reviewer<br/>record decision"]
  ADM -->|"provisions accounts<br/>& reference data"| PM
  PM -->|"creates project scope<br/>& membership"| SUB
  SUB -->|"submits revision"| PM
  PM -->|"assigns reviewer"| REV
  REV -->|"Approved as Noted → acknowledge<br/>Revise & Resubmit → new revision"| SUB
  classDef adm fill:#fee2e2,stroke:#dc2626,color:#7f1d1d,stroke-width:2px
  classDef pm fill:#dbeafe,stroke:#2563eb,color:#1e3a8a,stroke-width:2px
  classDef sub fill:#dcfce7,stroke:#16a34a,color:#14532d,stroke-width:2px
  classDef rev fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  class ADM adm
  class PM pm
  class SUB sub
  class REV rev
```

### 2.2 Submittal Lifecycle (Domain Model §6.4 — T1…T10)

```mermaid
%%{init: {'theme':'base','themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px'}}}%%
stateDiagram-v2
  direction LR
  [*] --> Draft : WS-SUB-001 create
  Draft --> Submitted : T1 · WS-SUB-004
  Draft --> Withdrawn : T2 · WS-SUB-007
  Submitted --> UnderReview : T3 · WS-PM-009
  UnderReview --> Approved : T4 · WS-REV-001
  UnderReview --> AwaitingAcknowledgement : T5 · WS-REV-002
  UnderReview --> RevisionRequired : T6 · WS-REV-003
  UnderReview --> Rejected : T7 · WS-REV-004
  AwaitingAcknowledgement --> Closed : T8 · WS-SUB-006
  RevisionRequired --> Submitted : T9 · WS-SUB-005
  RevisionRequired --> Abandoned : T10 · WS-SUB-008
  Approved --> [*]
  Rejected --> [*]
  Closed --> [*]
  Withdrawn --> [*]
  Abandoned --> [*]
```

| Status | Terminal? | Ball in court |
|---|---|---|
| Draft | – | 📤 Submitter |
| Submitted | – | 📐 Project Manager |
| UnderReview | – | 🔍 Reviewer |
| AwaitingAcknowledgement | – | 📤 Submitter |
| RevisionRequired | – | 📤 Submitter (create revision N+1 or abandon) |
| Approved · Rejected · Closed · Withdrawn · Abandoned | ✔ terminal (STATE-003) | — |

### 2.3 Reviewer Decision Outcomes

```mermaid
%%{init: {'theme':'base','themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px'}}}%%
flowchart LR
  UR(["🔍 UnderReview<br/>assigned reviewer decides"])
  A["✅ Approved<br/>comments optional<br/>TERMINAL · T4"]
  AN["📝 Approved as Noted<br/>comments optional (recommended)<br/>T5"]
  RR["🔁 Revise and Resubmit<br/>comments REQUIRED<br/>T6"]
  RJ["⛔ Rejected<br/>comments REQUIRED<br/>TERMINAL · T7"]
  UR --> A
  UR --> AN
  UR --> RR
  UR --> RJ
  AN -->|"Submitter acknowledges · WS-SUB-006"| CL(["🔒 Closed · T8"])
  RR -->|"new revision · WS-SUB-005"| SB(["📥 Submitted · T9"])
  RR -->|"abandon · WS-SUB-008"| AB(["🚫 Abandoned · T10"])
  RJ -.->|"replacement = new submittal"| NEW(["🆕 WS-SUB-001"])
  classDef ok fill:#d1fae5,stroke:#059669,color:#064e3b
  classDef warn fill:#fef3c7,stroke:#d97706,color:#78350f
  classDef bad fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef neutral fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  class A,CL ok
  class AN,RR,SB warn
  class RJ,AB bad
  class UR,NEW neutral
```

---

## 3. System Administrator Scenarios

> The System Administrator gates all other roles. Every scenario in this section produces an entity or reference-data record that downstream roles depend on (Workflow Reference §6.1).

### 🛡️ WS-ADM-001 — Provision a user account

**Actor:** System Administrator  ·  **Trigger:** Submits 'new user' form (email, display name, role, initial password)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Submits 'new user' form (email,<br/>display name, role, initial<br/>password)"])
  P{{"📋 Preconditions<br/>• Caller authenticated as System<br/>Administrator"}}
  A --> P
  S1["1 ⚙️ Application service calls<br/>IUserProvisioningService.CreateUserAsync(email,<br/>displayName, role, initialPassword)"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Validate: email RFC 5322 · role is a<br/>valid UserRole · display name 1–100<br/>chars"}}
  S1 --> S2
  class S2 chk
  S3["3 ⚙️ Infrastructure creates Identity user<br/>+ business User entity atomically in<br/>one transaction"]
  S2 --> S3
  class S3 app
  S4[["4 🧩 User.Create enforces INV-U-002 (Role<br/>immutable), INV-U-003 (Role valid)<br/>and Email VO validation"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 Transaction commits · Administrator<br/>communicates credentials out-of-band")]
  S4 --> S5
  class S5 com
  E1("⛔ Email already exists<br/>ConflictException<br/>➜ HTTP 409")
  S3 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Invalid email format<br/>ValueObjectValidationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Invalid role<br/>InvariantViolationException<br/>➜ HTTP 400")
  S4 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• Identity user + business User<br/>entity exist with matching IDs<br/>• User can log in<br/>🔄 State: None — user starts Active")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-U-001, INV-U-002, INV-U-003, TR-FR-010, TR-FR-011 |
|---|---|
| 🔄 State transition | None — user starts Active |
| 🔗 Related scenarios | WS-ADM-002, WS-PM-007 |

### 🛡️ WS-ADM-002 — Deactivate a user account

**Actor:** System Administrator  ·  **Trigger:** Selects a user and clicks 'Deactivate'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Selects a user and clicks<br/>'Deactivate'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target user exists and is Active"}}
  A --> P
  S1["1 ⚙️ Load user via<br/>IUserRepository.GetByIdAsync"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-008: user is not the assigned<br/>reviewer on any UnderReview<br/>submittal"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 User.Deactivate(at) → Status =<br/>Deactivated, sets DeactivatedAt"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ User is reviewer on an<br/>UnderReview submittal<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ User already Deactivated<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>UserStatus: Active ➜ Deactivated"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• User cannot log in<br/>• Historical actions remain<br/>attributed to the user")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-U-004, CROSS-008, TR-FR-013, TR-FR-014 |
|---|---|
| 🔄 State transition | UserStatus: Active ➜ Deactivated |
| 🔗 Related scenarios | WS-ADM-003, WS-REV-* (reviewer must not be deactivated while UnderReview) |

### 🛡️ WS-ADM-003 — Reactivate a user account

**Actor:** System Administrator  ·  **Trigger:** Selects a deactivated user and clicks 'Reactivate'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Selects a deactivated user and<br/>clicks 'Reactivate'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target user exists and is<br/>Deactivated"}}
  A --> P
  S1["1 ⚙️ Load user"]
  P --> S1
  class S1 app
  S2[["2 🧩 User.Reactivate() → Status = Active,<br/>clears DeactivatedAt"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ User already Active<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  T(["🔄 State transition<br/>UserStatus: Deactivated ➜ Active"])
  S3 --> T
  class T st
  Z("✅ Postconditions<br/>• User can log in again")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-U-004 |
|---|---|
| 🔄 State transition | UserStatus: Deactivated ➜ Active |
| 🔗 Related scenarios | WS-ADM-002 |

### 🛡️ WS-ADM-004 — Reset a user password (admin-driven)

**Actor:** System Administrator  ·  **Trigger:** Selects a user, clicks 'Reset Password', enters a new password

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Selects a user, clicks 'Reset<br/>Password', enters a new password"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target user exists"}}
  A --> P
  S1["1 ⚙️ Invoke Identity's admin<br/>password-reset mechanism"]
  P --> S1
  class S1 app
  S2["2 ⚙️ New password hashed and stored in<br/>AspNetUsers.PasswordHash"]
  S1 --> S2
  class S2 app
  S3["3 ⚙️ Administrator communicates the new<br/>password out-of-band"]
  S2 --> S3
  class S3 app
  E1("⛔ Password fails policy (12+<br/>chars, mixed case, digit,<br/>symbol)<br/>ConflictException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• User can log in with the new<br/>password<br/>• Existing sessions unaffected<br/>unless revoked separately<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-SR-002, TRD §5.1 password policy |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-AUTH-002 (user changes own password) |

### 🛡️ WS-ADM-005 — Register a responsible company

**Actor:** System Administrator  ·  **Trigger:** Submits 'new company' form (name, type, optional contact info)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Submits 'new company' form (name,<br/>type, optional contact info)"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator"}}
  A --> P
  S1[["1 🧩 ResponsibleCompany.Create(name,<br/>type)"]]
  P --> S1
  class S1 dom
  S2[["2 🧩 CompanyContact.Create validates<br/>contact fields (if provided): name ≤<br/>100 chars · phone 7–15 digits ·<br/>email RFC 5322"]]
  S1 --> S2
  class S2 dom
  S3["3 ⚙️ Status starts Active<br/>(archive/reactivate rules not yet<br/>applicable)"]
  S2 --> S3
  class S3 app
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Invalid company type<br/>InvariantViolationException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Invalid contact fields<br/>ValueObjectValidationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Company exists and can be<br/>referenced by submittals<br/>🔄 State: None (CompanyStatus.Active on<br/>creation)")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RC-001, INV-RC-002, INV-RC-003, TR-FR-020, TR-FR-021 |
|---|---|
| 🔄 State transition | None (CompanyStatus.Active on creation) |
| 🔗 Related scenarios | WS-ADM-006, WS-ADM-007, WS-ADM-008, WS-SUB-001 |

### 🛡️ WS-ADM-006 — Update a responsible company's contact information

**Actor:** System Administrator  ·  **Trigger:** Edits contact fields

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Edits contact fields"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target company exists and is<br/>Active"}}
  A --> P
  S1["1 ⚙️ Load company"]
  P --> S1
  class S1 app
  S2[["2 🧩 ResponsibleCompany.UpdateContact(name,<br/>phone, email, notes) — EnsureActive<br/>guard first"]]
  S1 --> S2
  class S2 dom
  S3[["3 🧩 CompanyContact.Create validates the<br/>new contact record"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Company is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Invalid email format<br/>ValueObjectValidationException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Contact information updated<br/>• Company remains Active<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RC-003, EntityActiveGuard |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-ADM-005, WS-ADM-007 |

### 🛡️ WS-ADM-007 — Archive a responsible company

**Actor:** System Administrator  ·  **Trigger:** Clicks 'Archive'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Clicks 'Archive'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target company exists and is<br/>Active"}}
  A --> P
  S1["1 ⚙️ Load company"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-007: no Active submittal<br/>references this company"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 ResponsibleCompany.Archive() →<br/>Status = Archived"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Active submittal references the<br/>company<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Company already Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>CompanyStatus: Active ➜ Archived"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• Company cannot be referenced by<br/>new submittals<br/>• Existing references remain valid<br/>(no data loss)")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | CROSS-007, INV-RC-* |
|---|---|
| 🔄 State transition | CompanyStatus: Active ➜ Archived |
| 🔗 Related scenarios | WS-ADM-008, WS-ADM-005 |

### 🛡️ WS-ADM-008 — Reactivate a responsible company

**Actor:** System Administrator  ·  **Trigger:** Clicks 'Reactivate'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Clicks 'Reactivate'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target company is Archived"}}
  A --> P
  S1["1 ⚙️ Load company"]
  P --> S1
  class S1 app
  S2[["2 🧩 ResponsibleCompany.Reactivate() →<br/>Status = Active"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Company already Active<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  T(["🔄 State transition<br/>CompanyStatus: Archived ➜ Active"])
  S3 --> T
  class T st
  Z("✅ Postconditions<br/>• Company can be referenced by new<br/>submittals again")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RC-* |
|---|---|
| 🔄 State transition | CompanyStatus: Archived ➜ Active |
| 🔗 Related scenarios | WS-ADM-007 |

### 🛡️ WS-ADM-009 — Add a spec section to the catalog

**Actor:** System Administrator  ·  **Trigger:** Submits 'new spec section' form (code in 'XX XX XX' format, title)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Submits 'new spec section' form<br/>(code in 'XX XX XX' format, title)"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator"}}
  A --> P
  S1[["1 🧩 SpecSection.Create(code, title)"]]
  P --> S1
  class S1 dom
  S2[["2 🧩 SpecSectionCode.Create validates<br/>format: three 2-digit groups 'NN NN<br/>NN' · whitespace normalized"]]
  S1 --> S2
  class S2 dom
  S3{{"3 🔎 Title length validated: 1–200 chars"}}
  S2 --> S3
  class S3 chk
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Invalid code format<br/>ValueObjectValidationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Code already exists (UC-02<br/>unique constraint)<br/>ConflictException<br/>➜ HTTP 409")
  S4 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Spec section exists in the tenant<br/>catalog, available for project<br/>selection<br/>🔄 State: None (SpecSectionStatus.Active<br/>on creation)")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-SS-001, INV-SS-002, INV-SS-003, TR-FR-023 |
|---|---|
| 🔄 State transition | None (SpecSectionStatus.Active on creation) |
| 🔗 Related scenarios | WS-ADM-010, WS-ADM-011, WS-ADM-012, WS-PM-005 |

### 🛡️ WS-ADM-010 — Rename a spec section

**Actor:** System Administrator  ·  **Trigger:** Edits the title

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Edits the title"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target spec section exists and<br/>is Active"}}
  A --> P
  S1["1 ⚙️ Load spec section"]
  P --> S1
  class S1 app
  S2[["2 🧩 SpecSection.Rename(newTitle) —<br/>EnsureActive guard first, then title<br/>validation"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Spec section is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Invalid title<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Title updated<br/>• Existing submittals keep their<br/>snapshot NumberSpecSectionCode<br/>(Data Model EX-02)<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-SS-003, EntityActiveGuard |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-ADM-009, WS-ADM-011 |

### 🛡️ WS-ADM-011 — Archive a spec section

**Actor:** System Administrator  ·  **Trigger:** Clicks 'Archive'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Clicks 'Archive'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target spec section exists and<br/>is Active"}}
  A --> P
  S1["1 ⚙️ Load spec section"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-006: archiving is always<br/>permitted (no requirement to be<br/>unreferenced)"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 SpecSection.Archive() → Status =<br/>Archived"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  T(["🔄 State transition<br/>SpecSectionStatus: Active ➜<br/>Archived"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• Cannot be added to new project<br/>selections<br/>• Existing selections and submittals<br/>continue to function")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | CROSS-006 |
|---|---|
| 🔄 State transition | SpecSectionStatus: Active ➜ Archived |
| 🔗 Related scenarios | WS-ADM-012, WS-PM-005 |

### 🛡️ WS-ADM-012 — Reactivate a spec section

**Actor:** System Administrator  ·  **Trigger:** Clicks 'Reactivate'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Clicks 'Reactivate'"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator<br/>• Target spec section is Archived"}}
  A --> P
  S1["1 ⚙️ Load spec section"]
  P --> S1
  class S1 app
  S2[["2 🧩 SpecSection.Reactivate() → Status =<br/>Active"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Spec section already Active<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  T(["🔄 State transition<br/>SpecSectionStatus: Archived ➜<br/>Active"])
  S3 --> T
  class T st
  Z("✅ Postconditions<br/>• Spec section can be selected by<br/>new projects")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | None beyond invariant |
|---|---|
| 🔄 State transition | SpecSectionStatus: Archived ➜ Active |
| 🔗 Related scenarios | WS-ADM-011 |

---

## 4. Project Manager Scenarios

> Project Manager scenarios create the project scope in which submittal work happens. Per Workflow Reference §6.2, the PM gates the Submitter's productive work and the Reviewer's decision recording.

### 📐 WS-PM-001 — Create a project

**Actor:** Project Manager  ·  **Trigger:** Submits 'new project' form (number, name, default review period in calendar days)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Submits 'new project' form<br/>(number, name, default review<br/>period in calendar days)"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager<br/>(ProjectManagerOnly policy)<br/>• Spec section catalog is<br/>populated (Workflow Ref §5.1.2<br/>step 2)"}}
  A --> P
  S1["1 ⚙️ ProjectsService.CreateProjectAsync(request)"]
  P --> S1
  class S1 app
  S2[["2 🧩 Project.Create(number, name,<br/>defaultReviewPeriodDays) validates:<br/>number 1–50 chars · name 1–200 chars<br/>· review period ≥ 1"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Duplicate project number (UC-01<br/>unique constraint)<br/>ConflictException<br/>➜ HTTP 409")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Review period below 1<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Project exists with Status =<br/>Active<br/>• No spec sections selected yet<br/>🔄 State: ProjectStatus.Active on<br/>creation")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-P-001, INV-P-002, INV-P-003, TR-FR-016, TR-FR-019 |
|---|---|
| 🔄 State transition | ProjectStatus.Active on creation |
| 🔗 Related scenarios | WS-PM-004, WS-PM-005, WS-PM-007 |

### 📐 WS-PM-002 — Archive a project

**Actor:** Project Manager  ·  **Trigger:** Clicks 'Archive Project'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Clicks 'Archive Project'"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>project member<br/>• Project is Active"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-009: no non-terminal<br/>submittals exist under this project"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Project.Archive() → Status =<br/>Archived"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Non-terminal submittals exist<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Project already Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>ProjectStatus: Active ➜ Archived"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• Project cannot create new<br/>submittals (TR-FR-018)<br/>• Existing terminal submittals<br/>remain readable")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | CROSS-009, TR-FR-017, TR-FR-018 |
|---|---|
| 🔄 State transition | ProjectStatus: Active ➜ Archived |
| 🔗 Related scenarios | WS-PM-003 |

### 📐 WS-PM-003 — Reactivate a project

**Actor:** Project Manager  ·  **Trigger:** Clicks 'Reactivate'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Clicks 'Reactivate'"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Project is Archived"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2[["2 🧩 Project.Reactivate() → Status =<br/>Active"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Project already Active<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  T(["🔄 State transition<br/>ProjectStatus: Archived ➜ Active"])
  S3 --> T
  class T st
  Z("✅ Postconditions<br/>• Project can accept new submittals<br/>again")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-017 |
|---|---|
| 🔄 State transition | ProjectStatus: Archived ➜ Active |
| 🔗 Related scenarios | WS-PM-002 |

### 📐 WS-PM-004 — Change the project's default review period

**Actor:** Project Manager  ·  **Trigger:** Edits the default review period in days

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Edits the default review period in<br/>days"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Project is Active"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2[["2 🧩 Project.ChangeDefaultReviewPeriod(newDays)<br/>— EnsureActive guard first, then<br/>newDays ≥ 1"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Project is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ newDays below 1<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• New default applies to future<br/>submissions only<br/>• Stored ReturnByDate of existing<br/>revisions NOT recalculated<br/>(INV-R-003, CROSS-012)<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-P-002, CROSS-012, TR-FR-019 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-004, WS-SUB-005 |

### 📐 WS-PM-005 — Select a spec section for a project

**Actor:** Project Manager  ·  **Trigger:** Selects a spec section from the tenant catalog

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a spec section from the<br/>tenant catalog"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Project is Active<br/>• Target spec section exists and<br/>is Active"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Cross-entity check: spec section<br/>exists and Status = Active"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Project.SelectSpecSection(specSectionId,<br/>byUserId, at) — EnsureActive guard,<br/>idempotent add (no-op if already<br/>selected)"]]
  S2 --> S3
  class S3 dom
  S4[["4 🧩 ProjectSpecSection record created<br/>with SelectedByUserId and SelectedAt"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 Transaction commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Spec section does not exist<br/>NotFoundException<br/>➜ HTTP 404")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Spec section is Archived (cannot<br/>be newly selected)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Project is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• Submittals may now reference this<br/>spec section within the project<br/>🔄 State: None")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-PSS-001, CROSS-006 (archived not selectable), TR-FR-024 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-ADM-009, WS-ADM-011, WS-PM-006, WS-SUB-001 |

### 📐 WS-PM-006 — Deselect a spec section from a project

**Actor:** Project Manager  ·  **Trigger:** Removes the spec section from the project's selection

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Removes the spec section from the<br/>project's selection"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Project is Active<br/>• Spec section is currently<br/>selected"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-005: no submittal references<br/>this spec section in this project"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Project.DeselectSpecSection(specSectionId)<br/>removes the ProjectSpecSection<br/>record (not selected → no-op,<br/>idempotent)"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ A submittal references the spec<br/>section<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• Spec section no longer available<br/>for new submittals in this project<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | CROSS-005 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-PM-005 |

### 📐 WS-PM-007 — Add a member to a project

**Actor:** Project Manager  ·  **Trigger:** Selects a user and clicks 'Add to Project'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a user and clicks 'Add to<br/>Project'"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Project is Active<br/>• Target user exists and is Active"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Cross-entity checks: user exists<br/>(IUserQueryService) · user is Active<br/>· user not already a member"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Project.AddMember(userId, byUserId,<br/>at) — EnsureActive guard, idempotent<br/>add"]]
  S2 --> S3
  class S3 dom
  S4[["4 🧩 ProjectMembership created with<br/>AddedByUserId and AddedAt"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 Transaction commits")]
  S4 --> S5
  class S5 com
  E1("⛔ User does not exist<br/>NotFoundException<br/>➜ HTTP 404")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ User is Deactivated<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Project is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• User can now access project data<br/>per TR-FR-008<br/>🔄 State: None")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-PM-001, TR-FR-008, TR-FR-015 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-PM-008, WS-ADM-001 |

### 📐 WS-PM-008 — Remove a member from a project

**Actor:** Project Manager  ·  **Trigger:** Selects a member and clicks 'Remove'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a member and clicks<br/>'Remove'"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• User is currently a member"}}
  A --> P
  S1["1 ⚙️ Load project"]
  P --> S1
  class S1 app
  S2[["2 🧩 Project.RemoveMember(userId) —<br/>EnsureActive guard, then remove from<br/>collection (not a member → no-op)"]]
  S1 --> S2
  class S2 dom
  S3[("3 💾 Transaction commits")]
  S2 --> S3
  class S3 com
  E1("⛔ Project is Archived<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• User loses access to project data<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-008 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-PM-007 |

### 📐 WS-PM-009 — Assign a reviewer to a submitted revision

**Actor:** Project Manager  ·  **Trigger:** Selects a Technical Reviewer and confirms assignment

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a Technical Reviewer and<br/>confirms assignment"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Submittal status = Submitted"}}
  A --> P
  S1["1 ⚙️ Load submittal via<br/>ISubmittalRepository.GetByIdAsync"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-004: reviewer exists · has<br/>TechnicalReviewer role · is a<br/>project member"}}
  S1 --> S2
  class S2 chk
  S3{{"3 🔎 Revision N+1: previous reviewer<br/>offered as default (TR-FR-039) · PM<br/>must confirm explicitly (TR-FR-040)"}}
  S2 --> S3
  class S3 chk
  S4[["4 🧩 Submittal.AssignReviewer(reviewerUserId,<br/>assignedByUserId, at) —<br/>EnsureReviewerCanBeAssigned (Status<br/>== Submitted)"]]
  S3 --> S4
  class S4 dom
  S5[["5 🧩 Creates Review · transitions to<br/>UnderReview · appends<br/>StatusTransition"]]
  S4 --> S5
  class S5 dom
  S6[("6 💾 Transaction commits")]
  S5 --> S6
  class S6 com
  E1("⛔ Reviewer not found<br/>NotFoundException<br/>➜ HTTP 404")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Reviewer role is not<br/>TechnicalReviewer<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Reviewer is not a project member<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E3
  class E3 err
  E4("⛔ Submittal status is not<br/>Submitted<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S4 -.->|"✗ fails"| E4
  class E4 err
  T(["🔄 State transition<br/>SubmittalStatus: Submitted ➜<br/>UnderReview  (T3)"])
  S6 --> T
  class T st
  Z("✅ Postconditions<br/>• Review exists<br/>• Status = UnderReview<br/>• Ball in court = Reviewer")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | CROSS-004, INV-RV-004, STATE-009, TR-FR-038, TR-FR-040, TR-FR-041 |
|---|---|
| 🔄 State transition | SubmittalStatus: Submitted ➜ UnderReview  (T3) |
| 🔗 Related scenarios | WS-PM-010, WS-REV-001 … WS-REV-004 |

### 📐 WS-PM-010 — Reassign a reviewer during review

**Actor:** Project Manager  ·  **Trigger:** Selects a new Technical Reviewer and enters an optional reason

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a new Technical Reviewer<br/>and enters an optional reason"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Submittal status = UnderReview<br/>• Review has no decision"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 CROSS-004: new reviewer valid<br/>(TechnicalReviewer + project member)"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Submittal.ReassignReviewer(newReviewerUserId,<br/>reassignedByUserId, at, reason) →<br/>Review.Reassign"]]
  S2 --> S3
  class S3 dom
  S4[["4 🧩 Appends ReviewReassignment audit<br/>record (ADR-0011) · updates<br/>ReviewerUserId, AssignedByUserId,<br/>AssignedAt"]]
  S3 --> S4
  class S4 dom
  S5["5 ⚙️ Submittal status remains UnderReview<br/>(non-transition operation)"]
  S4 --> S5
  class S5 app
  S6[("6 💾 Transaction commits")]
  S5 --> S6
  class S6 com
  E1("⛔ Submittal status is not<br/>UnderReview<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ New reviewer equals current<br/>reviewer (INV-RR-002)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Decision already recorded<br/>(INV-RV-001)<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• New reviewer assigned<br/>• Prior assignment retained in<br/>ReviewReassignment audit<br/>🔄 State: None (UnderReview ➜<br/>UnderReview)")
  S6 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RR-001, INV-RR-002, INV-RV-001, TR-FR-042 |
|---|---|
| 🔄 State transition | None (UnderReview ➜ UnderReview) |
| 🔗 Related scenarios | WS-PM-009 |

### 📐 WS-PM-011 — Set a planned Return-By date on a draft revision

**Actor:** Project Manager  ·  **Trigger:** Selects a planned Return-By date for the current revision

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Selects a planned Return-By date<br/>for the current revision"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Submittal status = Draft"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2[["2 🧩 Submittal.SetPlannedReturnByDate(plannedDate)<br/>— EnsurePlannedReturnByDateCanBeSet<br/>(Status == Draft) →<br/>CurrentRevision.SetPlannedReturnByDate"]]
  S1 --> S2
  class S2 dom
  S3["3 ⚙️ PlannedReturnByDate stored on the<br/>revision (not yet the effective<br/>ReturnByDate)"]
  S2 --> S3
  class S3 app
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Submittal not in Draft<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Revision already submitted<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Planned date stored<br/>• Will override the computed date at<br/>submission (CROSS-012)<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-R-004, CROSS-012, TR-FR-068 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-004, WS-SUB-005 |

### 📐 WS-PM-012 — Override a Return-By date on a submitted revision

**Actor:** Project Manager  ·  **Trigger:** Enters a new Return-By date and an optional reason

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Project Manager<br/>▶ Enters a new Return-By date and an<br/>optional reason"])
  P{{"📋 Preconditions<br/>• Caller is Project Manager and<br/>member<br/>• Submittal status ∈ {Submitted,<br/>UnderReview}"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2[["2 🧩 Submittal.OverrideReturnByDate(newDate,<br/>reason, overriddenByUserId, at) —<br/>EnsureReturnByDateCanBeOverridden"]]
  S1 --> S2
  class S2 dom
  S3[["3 🧩 Revision.OverrideReturnByDate<br/>creates ReturnByOverride audit<br/>(prior date, new date, user,<br/>timestamp, reason — ADR-0011) ·<br/>updates Revision.ReturnByDate"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Status not in {Submitted,<br/>UnderReview}<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ newDate equals current<br/>ReturnByDate (INV-RBO-002<br/>context)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ newDate precedes submission date<br/>(INV-RBO-002)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• Revision.ReturnByDate updated<br/>• Prior value preserved in<br/>ReturnByOverride audit<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RBO-001, INV-RBO-002, TR-FR-069, TR-FR-070 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-004 |

---

## 5. Submitter Scenarios

> Submitter scenarios create, submit and close submittals. Per Workflow Reference §6.3, the Submitter produces the revisions that trigger the reviewer's action.

### 📤 WS-SUB-001 — Create a submittal

**Actor:** Submitter  ·  **Trigger:** Submits 'new submittal' form (project, spec section, responsible company, type, title)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Submits 'new submittal' form<br/>(project, spec section,<br/>responsible company, type, title)"])
  P{{"📋 Preconditions<br/>• Caller is Submitter and project<br/>member<br/>• Project is Active<br/>• ≥ 1 spec section selected for<br/>the project<br/>• ≥ 1 Active responsible company<br/>exists"}}
  A --> P
  S1{{"1 🔎 Cross-checks: project Active<br/>(CROSS-001) · spec section selected<br/>(CROSS-002) · company Active<br/>(CROSS-003)"}}
  P --> S1
  class S1 chk
  S2["2 ⚙️ SubmittalNumberGenerator produces<br/>next number for (projectId,<br/>specSectionCode)"]
  S1 --> S2
  class S2 app
  S3[["3 🧩 Submittal.Create(projectId,<br/>specSectionId, responsibleCompanyId,<br/>type, number, title) — initial<br/>revision created in Draft<br/>(INV-S-001)"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 Repository adds the aggregate ·<br/>SaveChanges commits")]
  S3 --> S4
  class S4 com
  S5["5 ⚙️ Revision 1 exists in Draft with no<br/>documents"]
  S4 --> S5
  class S5 app
  E1("⛔ Project not Active<br/>InvariantViolationException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Spec section not selected for<br/>project<br/>InvariantViolationException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Company not Active or missing<br/>InvariantViolationException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E3
  class E3 err
  E4("⛔ Submittal number collision<br/>(concurrency) — user retries<br/>ConcurrencyConflictException<br/>➜ HTTP 409")
  S4 -.->|"✗ fails"| E4
  class E4 err
  Z("✅ Postconditions<br/>• Submittal exists in Draft<br/>• Ball in court = Submitter<br/>🔄 State: SubmittalStatus.Draft on<br/>creation")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-S-001…005, CROSS-001, CROSS-002, CROSS-003, CROSS-011, STATE-005, TR-FR-027, TR-FR-028, TR-FR-030, TR-FR-031 |
|---|---|
| 🔄 State transition | SubmittalStatus.Draft on creation |
| 🔗 Related scenarios | WS-SUB-002, WS-SUB-004, WS-SUB-007 |

### 📤 WS-SUB-002 — Add a document to the current draft revision

**Actor:** Submitter  ·  **Trigger:** Uploads a file

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Uploads a file"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status = Draft"}}
  A --> P
  S1{{"1 🔎 Validate content type against<br/>allowlist · size ≤ 100 MB ·<br/>magic-byte signature"}}
  P --> S1
  class S1 chk
  S2["2 ⚙️ IFileStorageService.SaveAsync stores<br/>the file → returns FileReference"]
  S1 --> S2
  class S2 app
  S3[["3 🧩 Submittal.AddDocument(fileReference)<br/>— EnsureDocumentsCanBeAdded (Status<br/>== Draft) →<br/>CurrentRevision.AddDocument"]]
  S2 --> S3
  class S3 dom
  S4[["4 🧩 SubmittalDocument entity created"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits file metadata<br/>row + document row atomically")]
  S4 --> S5
  class S5 com
  E1("⛔ File validation fails<br/>DomainException<br/>➜ HTTP 400")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Submittal not in Draft<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  E3("⚠️ DB commit fails after file save<br/>➜ Orphan file on disk · database<br/>has no dangling reference")
  S5 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• Revision gains one more document<br/>• STATE-008 (≥ 1 document before<br/>submission) closer to satisfiable<br/>🔄 State: None")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-D-001, INV-D-002, STATE-008 (precondition), TR-FR-033 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-003, WS-SUB-004, WS-QRY-003 |

### 📤 WS-SUB-003 — Remove a document from the current draft revision

**Actor:** Submitter  ·  **Trigger:** Clicks 'Remove' on a document

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Clicks 'Remove' on a document"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status = Draft<br/>• Document belongs to current<br/>revision"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2[["2 🧩 Submittal.RemoveDocument(documentId)<br/>— EnsureDocumentsCanBeRemoved →<br/>CurrentRevision.RemoveDocument"]]
  S1 --> S2
  class S2 dom
  S3["3 ⚙️ Document removed from revision ·<br/>file bytes may be orphaned (deferred<br/>cleanup)"]
  S2 --> S3
  class S3 app
  S4[("4 💾 Transaction commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Submittal not in Draft<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Document not owned by current<br/>revision<br/>PreconditionFailedException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Document no longer associated with<br/>the revision<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-D-002 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-002 |

### 📤 WS-SUB-004 — Submit the initial revision

**Actor:** Submitter  ·  **Trigger:** Clicks 'Submit'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Clicks 'Submit'"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status = Draft<br/>• Current revision has ≥ 1<br/>document (STATE-008)"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2["2 ⚙️ Read project.DefaultReviewPeriodDays<br/>via IProjectQueryService"]
  S1 --> S2
  class S2 app
  S3[["3 🧩 Submittal.SubmitRevision(byUserId,<br/>submittedAt,<br/>projectDefaultReviewPeriodDays) —<br/>Draft branch → SubmitInitialRevision"]]
  S2 --> S3
  class S3 dom
  S4{{"4 🔎 EnsureCurrentRevisionHasDocuments<br/>(STATE-008)"}}
  S3 --> S4
  class S4 chk
  S5[["5 🧩 Revision.MarkSubmitted:<br/>effectiveReturnByDate =<br/>PlannedReturnByDate ?? submittedAt +<br/>projectDefault · validates ≥<br/>submission date · sets SubmittedAt,<br/>SubmittedByUserId, ReturnByDate"]]
  S4 --> S5
  class S5 dom
  S6[["6 🧩 StatusTransition appended (Draft →<br/>Submitted) · Status = Submitted"]]
  S5 --> S6
  class S6 dom
  S7[("7 💾 SaveChanges commits")]
  S6 --> S7
  class S7 com
  E1("⛔ Status not Draft<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ No documents<br/>InvariantViolationException<br/>➜ HTTP 400")
  S4 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ projectDefaultReviewPeriodDays<br/>below 1<br/>InvariantViolationException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  T(["🔄 State transition<br/>SubmittalStatus: Draft ➜ Submitted<br/>(T1)"])
  S7 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Submitted<br/>• Ball in court = Project Manager<br/>(Workflow Ref §11.1)")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-R-003, INV-R-005, INV-R-006, STATE-006, STATE-008, CROSS-012, TR-FR-032, TR-FR-034, TR-FR-035, TR-FR-037 |
|---|---|
| 🔄 State transition | SubmittalStatus: Draft ➜ Submitted  (T1) |
| 🔗 Related scenarios | WS-PM-009, WS-PM-011, WS-SUB-005 |

### 📤 WS-SUB-005 — Create and submit a subsequent revision

**Actor:** Submitter  ·  **Trigger:** Uploads new documents and clicks 'Submit Revision N+1'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Uploads new documents and clicks<br/>'Submit Revision N+1'"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status =<br/>RevisionRequired<br/>• Previous revision decision =<br/>ReviseAndResubmit"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2["2 ⚙️ Read project.DefaultReviewPeriodDays"]
  S1 --> S2
  class S2 app
  S3[["3 🧩 Submittal.SubmitRevision(byUserId,<br/>submittedAt,<br/>projectDefaultReviewPeriodDays,<br/>documents) — RevisionRequired branch<br/>→ SubmitSubsequentRevision"]]
  S2 --> S3
  class S3 dom
  S4{{"4 🔎 EnsureNewRevisionHasDocuments<br/>(non-empty) ·<br/>EnsurePreviousRevisionRequiresResubmission<br/>(previous decision ==<br/>ReviseAndResubmit)"}}
  S3 --> S4
  class S4 chk
  S5[["5 🧩 Revision.CreateNext creates revision<br/>N+1 · AddDocuments attaches new<br/>documents atomically"]]
  S4 --> S5
  class S5 dom
  S6[["6 🧩 Revision N+1 MarkSubmitted computes<br/>its own ReturnByDate independently<br/>(CROSS-012) · sets SubmittedAt,<br/>SubmittedByUserId"]]
  S5 --> S6
  class S6 dom
  S7[["7 🧩 SetCurrentRevision updates<br/>CurrentRevisionId · appends revision<br/>N+1 to the aggregate"]]
  S6 --> S7
  class S7 dom
  S8[["8 🧩 StatusTransition appended<br/>(RevisionRequired → Submitted) ·<br/>Status = Submitted"]]
  S7 --> S8
  class S8 dom
  S9[("9 💾 SaveChanges commits")]
  S8 --> S9
  class S9 com
  E1("⛔ Status not RevisionRequired<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Previous decision is not<br/>ReviseAndResubmit (STATE-007)<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S4 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Documents empty<br/>InvariantViolationException<br/>➜ HTTP 400")
  S4 -.->|"✗ fails"| E3
  class E3 err
  T(["🔄 State transition<br/>SubmittalStatus: RevisionRequired<br/>➜ Submitted  (T9)"])
  S9 --> T
  class T st
  Z("✅ Postconditions<br/>• Revision N+1 Submitted with own<br/>ReturnByDate and documents<br/>• Status = Submitted<br/>• Ball in court = PM (must confirm<br/>reviewer, TR-FR-040)")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-R-001, INV-R-002, INV-R-003, INV-R-005, INV-R-006, STATE-007, STATE-008, CROSS-012, TR-FR-048 … TR-FR-055 |
|---|---|
| 🔄 State transition | SubmittalStatus: RevisionRequired ➜ Submitted  (T9) |
| 🔗 Related scenarios | WS-REV-003, WS-PM-009, WS-SUB-004 |

### 📤 WS-SUB-006 — Acknowledge an Approved as Noted decision

**Actor:** Submitter  ·  **Trigger:** Clicks 'Acknowledge', optionally enters comments

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Clicks 'Acknowledge', optionally<br/>enters comments"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status =<br/>AwaitingAcknowledgement<br/>• Current revision decision =<br/>ApprovedAsNoted"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.Acknowledge(acknowledgedByUserId,<br/>comments, at) —<br/>EnsureAcknowledgementCanBeRecorded<br/>(Status == AwaitingAcknowledgement)<br/>· EnsureDecisionCanBeAcknowledged<br/>(decision == ApprovedAsNoted)"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 Revision.CreateAcknowledgement<br/>creates Acknowledgement<br/>(AcknowledgedByUserId,<br/>AcknowledgedAt, optional Comments)"]]
  S2 --> S3
  class S3 dom
  S4[["4 🧩 StatusTransition appended<br/>(AwaitingAcknowledgement → Closed) ·<br/>Status = Closed · ClosedAt = at"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Status not<br/>AwaitingAcknowledgement<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Decision not ApprovedAsNoted<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>SubmittalStatus:<br/>AwaitingAcknowledgement ➜ Closed<br/>(T8)"])
  S5 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Closed (terminal)<br/>• Acknowledgement persisted<br/>• Reviewer comments retrievable via<br/>RULE-ACK-001")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-ACK-001, RULE-ACK-001, STATE-010, TR-FR-056 … TR-FR-059 |
|---|---|
| 🔄 State transition | SubmittalStatus: AwaitingAcknowledgement ➜ Closed  (T8) |
| 🔗 Related scenarios | WS-REV-002 |

### 📤 WS-SUB-007 — Withdraw a draft submittal

**Actor:** Submitter  ·  **Trigger:** Clicks 'Withdraw', enters a reason

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Clicks 'Withdraw', enters a reason"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status = Draft"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.Withdraw(reason,<br/>withdrawnByUserId, at) —<br/>EnsureCanBeWithdrawn (Status ==<br/>Draft) ·<br/>EnsureWithdrawalReasonProvided<br/>(reason non-empty)"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 StatusTransition appended (Draft →<br/>Withdrawn, with reason) · Status =<br/>Withdrawn · ClosedAt = at"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 SaveChanges commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Status not Draft<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Reason empty (INV-ST-001)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>SubmittalStatus: Draft ➜ Withdrawn<br/>(T2)"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Withdrawn (terminal)<br/>• Not equivalent to Rejected")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-ST-001, STATE-003, TR-FR-062, TR-FR-064, TR-FR-065 |
|---|---|
| 🔄 State transition | SubmittalStatus: Draft ➜ Withdrawn  (T2) |
| 🔗 Related scenarios | WS-SUB-001 |

### 📤 WS-SUB-008 — Abandon a submittal in Revision Required

**Actor:** Submitter  ·  **Trigger:** Clicks 'Abandon', enters a reason

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Submitter<br/>▶ Clicks 'Abandon', enters a reason"])
  P{{"📋 Preconditions<br/>• Caller is Submitter<br/>• Submittal status =<br/>RevisionRequired"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.Abandon(reason,<br/>abandonedByUserId, at) —<br/>EnsureCanBeAbandoned (Status ==<br/>RevisionRequired) ·<br/>EnsureAbandonmentReasonProvided<br/>(reason non-empty)"}}
  S1 --> S2
  class S2 chk
  S3[["3 🧩 StatusTransition appended<br/>(RevisionRequired → Abandoned, with<br/>reason) · Status = Abandoned ·<br/>ClosedAt = at"]]
  S2 --> S3
  class S3 dom
  S4[("4 💾 SaveChanges commits")]
  S3 --> S4
  class S4 com
  E1("⛔ Status not RevisionRequired<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Reason empty (INV-ST-001)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>SubmittalStatus: RevisionRequired<br/>➜ Abandoned  (T10)"])
  S4 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Abandoned (terminal)<br/>• Replacement requires a new<br/>submittal")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-ST-001, STATE-003, TR-FR-063, TR-FR-064, TR-FR-065 |
|---|---|
| 🔄 State transition | SubmittalStatus: RevisionRequired ➜ Abandoned  (T10) |
| 🔗 Related scenarios | WS-REV-003, WS-SUB-005 |

---

## 6. Technical Reviewer Scenarios

> Reviewer scenarios record the technical decision on a submitted revision (Workflow Reference §6.4). Each of the four decisions is a distinct scenario: different rules, transitions and downstream consequences.

### 🔍 WS-REV-001 — Record an Approved decision

**Actor:** Technical Reviewer  ·  **Trigger:** Clicks 'Record Decision → Approved'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Technical Reviewer<br/>▶ Clicks 'Record Decision →<br/>Approved'"])
  P{{"📋 Preconditions<br/>• Caller is the assigned reviewer<br/>• Submittal status = UnderReview"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.RecordDecision(reviewerUserId,<br/>Approved, comments, at) —<br/>EnsureDecisionCanBeRecorded (Status<br/>== UnderReview) ·<br/>EnsureAssignedReviewer (caller ==<br/>review.ReviewerUserId)"}}
  S1 --> S2
  class S2 chk
  S3{{"3 🔎 Review.RecordDecision validates:<br/>decision enum defined · no existing<br/>decision (INV-RV-001) · comments<br/>optional for Approved"}}
  S2 --> S3
  class S3 chk
  S4[["4 🧩 Review.Decision and DecidedAt set ·<br/>StatusTransition appended<br/>(UnderReview → Approved) · Status =<br/>Approved · ClosedAt = at"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Status not UnderReview<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Caller not the assigned reviewer<br/>PreconditionFailedException<br/>➜ HTTP 400 / 403")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Decision already recorded<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  T(["🔄 State transition<br/>SubmittalStatus: UnderReview ➜<br/>Approved  (T4)"])
  S5 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Approved (terminal)<br/>• No acknowledgement required")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RV-001, INV-RV-002 (n/a for Approved), INV-RV-003, INV-RV-004, STATE-003, TR-FR-043, TR-FR-045, TR-FR-046, TR-FR-047 |
|---|---|
| 🔄 State transition | SubmittalStatus: UnderReview ➜ Approved  (T4) |
| 🔗 Related scenarios | WS-PM-009 |

### 🔍 WS-REV-002 — Record an Approved as Noted decision

**Actor:** Technical Reviewer  ·  **Trigger:** Clicks 'Record Decision → Approved as Noted', enters comments (optional)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Technical Reviewer<br/>▶ Clicks 'Record Decision → Approved<br/>as Noted', enters comments<br/>(optional)"])
  P{{"📋 Preconditions<br/>• Caller is the assigned reviewer<br/>• Submittal status = UnderReview"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.RecordDecision(reviewerUserId,<br/>ApprovedAsNoted, comments, at) —<br/>EnsureDecisionCanBeRecorded (Status<br/>== UnderReview) ·<br/>EnsureAssignedReviewer (caller ==<br/>review.ReviewerUserId)"}}
  S1 --> S2
  class S2 chk
  S3{{"3 🔎 Review.RecordDecision sets Decision,<br/>DecidedAt · comments stored<br/>(optional but recommended — the<br/>Submitter will acknowledge them)"}}
  S2 --> S3
  class S3 chk
  S4[["4 🧩 StatusTransition appended<br/>(UnderReview →<br/>AwaitingAcknowledgement) · Status =<br/>AwaitingAcknowledgement"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Status not UnderReview<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Caller not the assigned reviewer<br/>PreconditionFailedException<br/>➜ HTTP 400 / 403")
  S2 -.->|"✗ fails"| E2
  class E2 err
  E3("⛔ Decision already recorded<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E3
  class E3 err
  T(["🔄 State transition<br/>SubmittalStatus: UnderReview ➜<br/>AwaitingAcknowledgement  (T5)"])
  S5 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = AwaitingAcknowledgement<br/>• Ball in court = Submitter<br/>(Workflow Ref §11.1)<br/>• Submitter must acknowledge to<br/>close")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RV-001, INV-RV-002 (n/a), INV-RV-003, TR-FR-043, TR-FR-044, TR-FR-046, TR-FR-060 |
|---|---|
| 🔄 State transition | SubmittalStatus: UnderReview ➜ AwaitingAcknowledgement  (T5) |
| 🔗 Related scenarios | WS-SUB-006 |

### 🔍 WS-REV-003 — Record a Revise and Resubmit decision

**Actor:** Technical Reviewer  ·  **Trigger:** Clicks 'Record Decision → Revise and Resubmit', enters required comments

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Technical Reviewer<br/>▶ Clicks 'Record Decision → Revise<br/>and Resubmit', enters required<br/>comments"])
  P{{"📋 Preconditions<br/>• Caller is the assigned reviewer<br/>• Submittal status = UnderReview"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.RecordDecision(reviewerUserId,<br/>ReviseAndResubmit, comments, at) —<br/>EnsureDecisionCanBeRecorded (Status<br/>== UnderReview) ·<br/>EnsureAssignedReviewer (caller ==<br/>review.ReviewerUserId)"}}
  S1 --> S2
  class S2 chk
  S3{{"3 🔎 Review.RecordDecision:<br/>EnsureCommentsProvidedWhenRequired<br/>(INV-RV-002 — comments must be<br/>non-empty)"}}
  S2 --> S3
  class S3 chk
  S4[["4 🧩 Decision, DecidedAt, Comments set ·<br/>StatusTransition appended<br/>(UnderReview → RevisionRequired) ·<br/>Status = RevisionRequired"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Status not UnderReview<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Comments empty (INV-RV-002)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>SubmittalStatus: UnderReview ➜<br/>RevisionRequired  (T6)"])
  S5 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = RevisionRequired<br/>• Ball in court = Submitter (must<br/>create revision N+1 or abandon)")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RV-001, INV-RV-002, INV-RV-003, TR-FR-043, TR-FR-045, TR-FR-048, TR-FR-049 |
|---|---|
| 🔄 State transition | SubmittalStatus: UnderReview ➜ RevisionRequired  (T6) |
| 🔗 Related scenarios | WS-SUB-005, WS-SUB-008 |

### 🔍 WS-REV-004 — Record a Rejected decision

**Actor:** Technical Reviewer  ·  **Trigger:** Clicks 'Record Decision → Rejected', enters required comments

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 Technical Reviewer<br/>▶ Clicks 'Record Decision →<br/>Rejected', enters required<br/>comments"])
  P{{"📋 Preconditions<br/>• Caller is the assigned reviewer<br/>• Submittal status = UnderReview"}}
  A --> P
  S1["1 ⚙️ Load submittal"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Submittal.RecordDecision(reviewerUserId,<br/>Rejected, comments, at) —<br/>EnsureDecisionCanBeRecorded (Status<br/>== UnderReview) ·<br/>EnsureAssignedReviewer (caller ==<br/>review.ReviewerUserId)"}}
  S1 --> S2
  class S2 chk
  S3{{"3 🔎 Review.RecordDecision: comments<br/>required (INV-RV-002)"}}
  S2 --> S3
  class S3 chk
  S4[["4 🧩 Decision, DecidedAt, Comments set ·<br/>StatusTransition appended<br/>(UnderReview → Rejected) · Status =<br/>Rejected · ClosedAt = at"]]
  S3 --> S4
  class S4 dom
  S5[("5 💾 SaveChanges commits")]
  S4 --> S5
  class S5 com
  E1("⛔ Status not UnderReview<br/>InvalidStateTransitionException<br/>➜ HTTP 400")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Comments empty (INV-RV-002)<br/>InvariantViolationException<br/>➜ HTTP 400")
  S3 -.->|"✗ fails"| E2
  class E2 err
  T(["🔄 State transition<br/>SubmittalStatus: UnderReview ➜<br/>Rejected  (T7)"])
  S5 --> T
  class T st
  Z("✅ Postconditions<br/>• Status = Rejected (terminal)<br/>• No further transitions<br/>• Replacement requires a new<br/>submittal (Business Model §8.5)")
  T --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-RV-001, INV-RV-002, INV-RV-003, STATE-003, TR-FR-043, TR-FR-045, TR-FR-047 |
|---|---|
| 🔄 State transition | SubmittalStatus: UnderReview ➜ Rejected  (T7) |
| 🔗 Related scenarios | WS-SUB-001 (replacement via new submittal) |

---

## 7. Query and Read Scenarios

> Query scenarios return data but never change state. Per Application Design §3.4 (QM-01 … QM-04), queries delegate to query contracts, never load entities, and return DTOs.

### 📊 WS-QRY-001 — View the dashboard (reminders and summary)

**Actor:** All authenticated roles  ·  **Trigger:** Navigates to the home dashboard

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles<br/>▶ Navigates to the home dashboard"])
  P{{"📋 Preconditions<br/>• Caller is authenticated"}}
  A --> P
  S1["1 ⚙️ DashboardService composes results<br/>from ISubmittalQueryService,<br/>IProjectQueryService,<br/>ICurrentUserService"]
  P --> S1
  class S1 app
  S2["2 ⚙️ Queries execute sequentially on the<br/>shared scoped DbContext (App Design<br/>§5.2 RQ-04, corrected to sequential)"]
  S1 --> S2
  class S2 app
  S3("🔀 Shape results by caller role")
  S2 --> S3
  M3(( ))
  B3_1_1["Own submittals that are<br/>AwaitingAcknowledgement or<br/>RevisionRequired"]
  S3 -->|"Submitter"| B3_1_1
  class B3_1_1 app
  B3_1_1 --> M3
  B3_2_1["Managed-project submittals:<br/>Submitted (awaiting reviewer) +<br/>approaching/past ReturnByDate"]
  S3 -->|"Project Manager"| B3_2_1
  class B3_2_1 app
  B3_2_1 --> M3
  B3_3_1["UnderReview where caller is<br/>assigned reviewer +<br/>approaching/past ReturnByDate"]
  S3 -->|"Technical Reviewer"| B3_3_1
  class B3_3_1 app
  B3_3_1 --> M3
  B3_4_1["System counts and overview"]
  S3 -->|"System Administrator"| B3_4_1
  class B3_4_1 app
  B3_4_1 --> M3
  class S3 fork
  class M3 fork
  S4["4 ⚙️ Results returned as DTOs · view<br/>renders"]
  M3 --> S4
  class S4 app
  E1("⛔ Caller unauthenticated<br/>AuthorizationException<br/>➜ HTTP 403")
  S1 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-075, TR-FR-074 (reminders) |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-QRY-002 |

### 📊 WS-QRY-002 — Search and filter submittals

**Actor:** All authenticated roles (results filtered by authorization)  ·  **Trigger:** Submits filter criteria (project, spec section, status, company, reviewer, due-date range, overdue flag, search term)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles<br/>(results filtered by<br/>authorization)<br/>▶ Submits filter criteria (project,<br/>spec section, status, company,<br/>reviewer, due-date range, overdue<br/>flag, search term)"])
  P{{"📋 Preconditions<br/>• Caller is authenticated"}}
  A --> P
  S1["1 ⚙️ Controller binds filter into<br/>SubmittalListFilter (all properties<br/>optional, PF-01)"]
  P --> S1
  class S1 app
  S2["2 ⚙️ ISubmittalQueryService.ListAsync(filter,<br/>page, pageSize)"]
  S1 --> S2
  class S2 app
  S3{{"3 🔎 Authorization filter applied:<br/>project membership ·<br/>assigned-reviewer isolation for<br/>TechnicalReviewer"}}
  S2 --> S3
  class S3 chk
  S4["4 ⚙️ Project into SubmittalListItemDto ·<br/>server-side pagination → PagedResult<br/>of SubmittalListItemDto"]
  S3 --> S4
  class S4 app
  E1("⛔ Caller unauthenticated<br/>AuthorizationException<br/>➜ HTTP 403")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⚠️ Page size exceeds cap<br/>➜ Capped at 100")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-008, TR-FR-009, TR-FR-076, TR-FR-077 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-QRY-003 |

### 📊 WS-QRY-003 — View submittal details and revision history

**Actor:** All authenticated roles with project access  ·  **Trigger:** Clicks a submittal in a list

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles with<br/>project access<br/>▶ Clicks a submittal in a list"])
  P{{"📋 Preconditions<br/>• Caller is a project member (or<br/>System Administrator) with<br/>access to this submittal"}}
  A --> P
  S1{{"1 🔎 Verify access via<br/>IProjectQueryService.IsMember<br/>(System Administrator bypasses,<br/>TR-FR-008)"}}
  P --> S1
  class S1 chk
  S2["2 ⚙️ ISubmittalQueryService.GetByIdAsync<br/>returns SubmittalDetailsDto: all<br/>revisions, decisions, documents"]
  S1 --> S2
  class S2 app
  S3["3 ⚙️ Historical revisions and decisions<br/>included unmodified (INV-R-006,<br/>INV-RV-001)"]
  S2 --> S3
  class S3 app
  S4["4 ⚙️ Documents listed with metadata<br/>(IFileStorageService.GetMetadataAsync<br/>per file, File Storage Design v2.0)"]
  S3 --> S4
  class S4 app
  S5["5 ⚙️ View renders details"]
  S4 --> S5
  class S5 app
  E1("⛔ Caller not a project member<br/>AuthorizationException<br/>➜ HTTP 403")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⛔ Submittal not found<br/>NotFoundException<br/>➜ HTTP 404")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S5 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-008, TR-FR-051, TR-FR-052, TR-FR-053 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-SUB-002, WS-SUB-003, WS-QRY-004 |

### 📊 WS-QRY-004 — View submittal audit trail

**Actor:** All authenticated roles with project access  ·  **Trigger:** Opens the 'History' tab on a submittal

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles with<br/>project access<br/>▶ Opens the 'History' tab on a<br/>submittal"])
  P{{"📋 Preconditions<br/>• Caller is a project member (or<br/>System Administrator) with<br/>access to this submittal"}}
  A --> P
  S1["1 ⚙️ ISubmittalQueryService.GetAuditHistoryAsync(submittalId)"]
  P --> S1
  class S1 app
  S2["2 ⚙️ Returns StatusTransitions ordered by<br/>ChangedAt: FromStatus, ToStatus,<br/>ChangedByUserId, ChangedAt, Reason"]
  S1 --> S2
  class S2 app
  S3["3 ⚙️ ReturnByOverrides and<br/>ReviewReassignments also exposed via<br/>the query contract"]
  S2 --> S3
  class S3 app
  S4["4 ⚙️ View renders the ordered audit trail"]
  S3 --> S4
  class S4 app
  E1("⛔ Caller not a project member<br/>AuthorizationException<br/>➜ HTTP 403")
  S1 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | INV-ST-002 (immutability), RULE-ACK-001, TR-FR-047 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-QRY-003 |

### 📊 WS-QRY-005 — View project list and details

**Actor:** All authenticated roles (results filtered by membership)  ·  **Trigger:** Navigates to project list or project details

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles<br/>(results filtered by<br/>membership)<br/>▶ Navigates to project list or<br/>project details"])
  P{{"📋 Preconditions<br/>• Caller is authenticated"}}
  A --> P
  S1["1 ⚙️ Application service delegates to<br/>IProjectQueryService"]
  P --> S1
  class S1 app
  S2{{"2 🔎 List returns only projects the<br/>caller is a member of (System<br/>Administrator sees all)"}}
  S1 --> S2
  class S2 chk
  S3["3 ⚙️ Details: project metadata · selected<br/>spec sections · members · submittal<br/>counts · default review period"]
  S2 --> S3
  class S3 app
  E1("⛔ Caller not a project member<br/>AuthorizationException<br/>➜ HTTP 403")
  S2 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-008 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-PM-001 |

### 📊 WS-QRY-006 — View user list (System Administrator only)

**Actor:** System Administrator  ·  **Trigger:** Navigates to user management

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 System Administrator<br/>▶ Navigates to user management"])
  P{{"📋 Preconditions<br/>• Caller is System Administrator"}}
  A --> P
  S1["1 ⚙️ IUserQueryService.ListAsync(filter,<br/>page, pageSize)"]
  P --> S1
  class S1 app
  S2["2 ⚙️ Returns UserListItemDto (display<br/>name, email, role, status) with<br/>pagination"]
  S1 --> S2
  class S2 app
  S3["3 ⚙️ Active and deactivated users are<br/>filterable"]
  S2 --> S3
  class S3 app
  E1("⛔ Caller not System Administrator<br/>AuthorizationException<br/>➜ HTTP 403")
  S1 -.->|"✗ fails"| E1
  class E1 err
  Z("✅ Postconditions<br/>• None (read-only)<br/>🔄 State: None")
  S3 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-004 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-ADM-001, WS-ADM-002 |

---

## 8. Cross-Cutting Scenarios

> Authentication and self-service scenarios available to every role.

### 🔐 WS-AUTH-001 — Sign in / sign out

**Actor:** All authenticated roles  ·  **Trigger:** Submits credentials (sign in) or clicks 'Sign out'

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles<br/>▶ Submits credentials (sign in) or<br/>clicks 'Sign out'"])
  P{{"📋 Preconditions<br/>• User has a provisioned account"}}
  A --> P
  S1("🔀 Sign in or sign out?")
  P --> S1
  M1(( ))
  B1_1_1["Controller invokes<br/>SignInManager.PasswordSignInAsync(email,<br/>password)"]
  S1 -->|"Sign in"| B1_1_1
  class B1_1_1 app
  B1_1_2["Success: cookie issued (HttpOnly ·<br/>Secure in prod · SameSite=Strict ·<br/>60-min sliding) → redirect to<br/>requested URL or dashboard"]
  B1_1_1 --> B1_1_2
  class B1_1_2 app
  B1_1_3["Failure: generic error (no user<br/>enumeration)"]
  B1_1_2 --> B1_1_3
  class B1_1_3 app
  B1_1_3 --> M1
  B1_2_1["Controller invokes<br/>SignInManager.SignOutAsync"]
  S1 -->|"Sign out"| B1_2_1
  class B1_2_1 app
  B1_2_2["Cookie cleared → redirect to login"]
  B1_2_1 --> B1_2_2
  class B1_2_2 app
  B1_2_2 --> M1
  class S1 fork
  class M1 fork
  E1("⚠️ Invalid credentials<br/>➜ Re-render with generic error")
  S1 -.->|"✗ fails"| E1
  class E1 err
  E2("⚠️ Account deactivated<br/>➜ Same generic error (no<br/>enumeration)")
  S1 -.->|"✗ fails"| E2
  class E2 err
  E3("⚠️ Lockout active (5 failed<br/>attempts)<br/>➜ 15-minute lockout message")
  S1 -.->|"✗ fails"| E3
  class E3 err
  Z("✅ Postconditions<br/>• Authenticated cookie present (sign<br/>in) or absent (sign out)<br/>🔄 State: None")
  M1 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-001, TR-FR-014, TRD §5.1 lockout policy, Security Design §3 |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-AUTH-002, WS-ADM-002 |

### 🔐 WS-AUTH-002 — Change own password

**Actor:** All authenticated roles  ·  **Trigger:** Submits 'change password' form (current, new, confirmation)

```mermaid
%%{init: {'theme':'base','flowchart':{'curve':'basis','htmlLabels':false,'nodeSpacing':28,'rankSpacing':38},'themeVariables':{'fontFamily':'Inter, Segoe UI, Helvetica, Arial, sans-serif','fontSize':'14px','lineColor':'#64748b'}}}%%
flowchart TD
  A(["👤 All authenticated roles<br/>▶ Submits 'change password' form<br/>(current, new, confirmation)"])
  P{{"📋 Preconditions<br/>• Caller is authenticated"}}
  A --> P
  S1["1 ⚙️ Controller invokes<br/>UserManager.ChangePasswordAsync"]
  P --> S1
  class S1 app
  S2{{"2 🔎 Identity validates current password<br/>and new-password policy (12+ chars,<br/>mixed case, digit, symbol)"}}
  S1 --> S2
  class S2 chk
  S3["3 ⚙️ New password hashed and stored"]
  S2 --> S3
  class S3 app
  S4["4 ⚙️ User redirected with confirmation"]
  S3 --> S4
  class S4 app
  E1("⚠️ Current password incorrect<br/>➜ Re-render with error")
  S2 -.->|"✗ fails"| E1
  class E1 err
  E2("⚠️ New password fails policy<br/>➜ Re-render with error")
  S2 -.->|"✗ fails"| E2
  class E2 err
  Z("✅ Postconditions<br/>• Password changed<br/>• User can log in with the new<br/>password<br/>🔄 State: None")
  S4 --> Z
  class A actor
  class P pre
  class Z post
  classDef actor fill:#1e3a8a,stroke:#172554,color:#ffffff,stroke-width:2px
  classDef pre fill:#fef3c7,stroke:#d97706,color:#78350f,stroke-width:2px
  classDef app fill:#f1f5f9,stroke:#64748b,color:#0f172a
  classDef chk fill:#ede9fe,stroke:#7c3aed,color:#3b0764
  classDef dom fill:#dbeafe,stroke:#2563eb,color:#1e3a8a
  classDef com fill:#dcfce7,stroke:#16a34a,color:#14532d
  classDef err fill:#fee2e2,stroke:#dc2626,color:#7f1d1d
  classDef st fill:#f3e8ff,stroke:#9333ea,color:#581c87,stroke-width:2px
  classDef post fill:#d1fae5,stroke:#059669,color:#064e3b,stroke-width:2px
  classDef fork fill:#fff7ed,stroke:#ea580c,color:#7c2d12
```

| 📜 Rules enforced | TR-FR-012, TR-SR-002, TRD §5.1 password policy |
|---|---|
| 🔄 State transition | None |
| 🔗 Related scenarios | WS-ADM-004, WS-AUTH-001 |

---

## 9. Scenario-to-Rule Traceability

Every rule in Domain Model v1.2 is indexed to the scenarios that exercise or enforce it (used for QA coverage).

### 9.1 Cross-Aggregate Rules (CROSS)

| Rule | Description | Enforced by |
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

### 9.2 State Machine Rules (STATE)

| Rule | Description | Enforced by |
|---|---|---|
| **STATE-001** | Status is always a `SubmittalStatus` value | All WS-SUB and WS-REV scenarios |
| **STATE-002** | Status always equals the derived status | All WS-SUB and WS-REV scenarios |
| **STATE-003** | Terminal status cannot transition to any other status | Implicit in all scenario preconditions |
| **STATE-004** | Every status change creates a `StatusTransition` record | WS-SUB-004 … WS-SUB-008, WS-REV-001 … WS-REV-004, WS-PM-009 |
| **STATE-005** | Submittal in Draft has exactly one revision with `SubmittedAt == null` | WS-SUB-001, WS-SUB-004 |
| **STATE-006** | Non-Draft status (except Withdrawn/Abandoned) has at least one submitted revision | WS-SUB-004, WS-SUB-005 |
| **STATE-007** | New revision only when current revision has ReviseAndResubmit | WS-SUB-005 |
| **STATE-008** | Revision only submitted when it has at least one document | WS-SUB-004, WS-SUB-005 |
| **STATE-009** | Reviewer only assigned to a submitted revision with no existing review | WS-PM-009 |
| **STATE-010** | Acknowledgement only for ApprovedAsNoted decision | WS-SUB-006 |

### 9.3 Entity Invariants (INV)

The complete INV list (`INV-P-*`, `INV-PSS-*`, `INV-PM-*`, `INV-SS-*`, `INV-RC-*`, `INV-U-*`, `INV-S-*`, `INV-R-*`, `INV-D-*`, `INV-RV-*`, `INV-ACK-*`, `INV-RBO-*`, `INV-RR-*`, `INV-ST-*`) is enforced by the entity methods named in each scenario's main flow. No scenario exercises an invariant that is not already enforced by a domain method — the domain is the sole authority.

### 9.4 Additional Business Rules (RULE)

| Rule | Description | Enforced by |
|---|---|---|
| **RULE-ACK-001** | Acknowledged comments retrieved via `Revision.Review.Comments`, no copy stored | WS-SUB-006, WS-QRY-004 |

---

## 10. Scenario Index

Quick reference of all **44** business scenarios.

| ID | Name | Actor | Changes state? |
|---|---|---|---|
| **WS-ADM-001** | Provision a user account | System Administrator | No |
| **WS-ADM-002** | Deactivate a user account | System Administrator | UserStatus: Active ➜ Deactivated |
| **WS-ADM-003** | Reactivate a user account | System Administrator | UserStatus: Deactivated ➜ Active |
| **WS-ADM-004** | Reset a user password (admin-driven) | System Administrator | No |
| **WS-ADM-005** | Register a responsible company | System Administrator | No |
| **WS-ADM-006** | Update a responsible company's contact information | System Administrator | No |
| **WS-ADM-007** | Archive a responsible company | System Administrator | CompanyStatus: Active ➜ Archived |
| **WS-ADM-008** | Reactivate a responsible company | System Administrator | CompanyStatus: Archived ➜ Active |
| **WS-ADM-009** | Add a spec section to the catalog | System Administrator | No |
| **WS-ADM-010** | Rename a spec section | System Administrator | No |
| **WS-ADM-011** | Archive a spec section | System Administrator | SpecSectionStatus: Active ➜ Archived |
| **WS-ADM-012** | Reactivate a spec section | System Administrator | SpecSectionStatus: Archived ➜ Active |
| **WS-PM-001** | Create a project | Project Manager | Yes — ProjectStatus.Active on creation |
| **WS-PM-002** | Archive a project | Project Manager | ProjectStatus: Active ➜ Archived |
| **WS-PM-003** | Reactivate a project | Project Manager | ProjectStatus: Archived ➜ Active |
| **WS-PM-004** | Change the project's default review period | Project Manager | No |
| **WS-PM-005** | Select a spec section for a project | Project Manager | No |
| **WS-PM-006** | Deselect a spec section from a project | Project Manager | No |
| **WS-PM-007** | Add a member to a project | Project Manager | No |
| **WS-PM-008** | Remove a member from a project | Project Manager | No |
| **WS-PM-009** | Assign a reviewer to a submitted revision | Project Manager | SubmittalStatus: Submitted ➜ UnderReview  (T3) |
| **WS-PM-010** | Reassign a reviewer during review | Project Manager | No |
| **WS-PM-011** | Set a planned Return-By date on a draft revision | Project Manager | No |
| **WS-PM-012** | Override a Return-By date on a submitted revision | Project Manager | No |
| **WS-SUB-001** | Create a submittal | Submitter | Yes — SubmittalStatus.Draft on creation |
| **WS-SUB-002** | Add a document to the current draft revision | Submitter | No |
| **WS-SUB-003** | Remove a document from the current draft revision | Submitter | No |
| **WS-SUB-004** | Submit the initial revision | Submitter | SubmittalStatus: Draft ➜ Submitted  (T1) |
| **WS-SUB-005** | Create and submit a subsequent revision | Submitter | SubmittalStatus: RevisionRequired ➜ Submitted  (T9) |
| **WS-SUB-006** | Acknowledge an Approved as Noted decision | Submitter | SubmittalStatus: AwaitingAcknowledgement ➜ Closed  (T8) |
| **WS-SUB-007** | Withdraw a draft submittal | Submitter | SubmittalStatus: Draft ➜ Withdrawn  (T2) |
| **WS-SUB-008** | Abandon a submittal in Revision Required | Submitter | SubmittalStatus: RevisionRequired ➜ Abandoned  (T10) |
| **WS-REV-001** | Record an Approved decision | Technical Reviewer | SubmittalStatus: UnderReview ➜ Approved  (T4) |
| **WS-REV-002** | Record an Approved as Noted decision | Technical Reviewer | SubmittalStatus: UnderReview ➜ AwaitingAcknowledgement  (T5) |
| **WS-REV-003** | Record a Revise and Resubmit decision | Technical Reviewer | SubmittalStatus: UnderReview ➜ RevisionRequired  (T6) |
| **WS-REV-004** | Record a Rejected decision | Technical Reviewer | SubmittalStatus: UnderReview ➜ Rejected  (T7) |
| **WS-QRY-001** | View the dashboard (reminders and summary) | All authenticated roles | No |
| **WS-QRY-002** | Search and filter submittals | All authenticated roles | No |
| **WS-QRY-003** | View submittal details and revision history | All authenticated roles with project access | No |
| **WS-QRY-004** | View submittal audit trail | All authenticated roles with project access | No |
| **WS-QRY-005** | View project list and details | All authenticated roles | No |
| **WS-QRY-006** | View user list (System Administrator only) | System Administrator | No |
| **WS-AUTH-001** | Sign in / sign out | All authenticated roles | No |
| **WS-AUTH-002** | Change own password | All authenticated roles | No |

**Total:** 44 scenarios — 12 System Administrator · 12 Project Manager · 8 Submitter · 4 Technical Reviewer · 6 Query · 2 Cross-cutting.

---

## 11. Conclusion

This document defines every business scenario Submittal Tracker supports. Each scenario is a user intent with a technical contract: a named actor, explicit preconditions, a specific domain method invocation, a defined exception taxonomy, and a traceable reference back to the Domain Model rules that enforce it.

**Three properties make the catalog complete**

1. 🧭 **Coverage.** Every state transition in Domain Model §6.4 is produced by exactly one scenario (T1 = WS-SUB-004, T2 = WS-SUB-007, T3 = WS-PM-009, T4–T7 = WS-REV-001 … WS-REV-004, T8 = WS-SUB-006, T9 = WS-SUB-005, T10 = WS-SUB-008). Every CROSS rule has at least one scenario that exercises it. Every INV rule is enforced by the domain method the scenario invokes.
2. 🔗 **Traceability.** Each scenario names the domain method it calls, the invariant or cross-aggregate rule it must satisfy, and the domain exception thrown on failure — making each scenario a testable specification.
3. 🧱 **Boundary clarity.** Query scenarios (§7) do not change state and do not load entities. Mutation scenarios (§3–§6) load the aggregate, invoke the domain method, and let the domain enforce its invariants.

**Aggregate-root discipline (ADR-0017).** Scenarios requiring a domain method call go through the aggregate root: `Submittal` for anything touching revisions, reviews, acknowledgements, audit records or submittal status; `Project` for spec-section selections and memberships. Standalone entities (User, SpecSection, ResponsibleCompany) use their own methods.

A developer implementing a scenario, a QA engineer writing a test, and a reviewer verifying completeness all work from the same specification: preconditions, main flow, exception flows, and the rules to enforce.

---

<div align="center">End of document</div>
