# Construction Submittal Tracker

## Web Layer Architecture Design Document

| Field | Details |
|---|---|
| **Document Type** | Web Layer Architecture Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Approved |
| **Aligned With** | Architecture Design v2.1, Domain Design v1.0, Application Design v1.3, ADR-0001, ADR-0004, ADR-0013, ADR-0015 |
| **Supersedes** | Presentation Design v1.0 §2 (folder structure), §3 (controller design), §4 (view organization) |
| **Audience** | Development team, architects, QA, future maintainers |

---

## Table of Contents

1. Purpose and Scope
2. Core Principle: Workflow-Based Vertical Slices
3. Directory Structure
4. Three-Tier Sharing Model
5. The Layer Question: `_Shared/` vs. Application
6. Architectural Decisions
7. Layer Integration
8. Migration Approach
9. Anti-Patterns
10. Stop Conditions
11. Non-Negotiable Principles
12. Rejected Approaches
13. Relationship to Existing Documents
14. Conclusion

---

## 1. Purpose and Scope

### 1.1 Purpose

This document defines the architectural organization of the Web layer (Presentation Layer) for the Construction Submittal Tracker. It establishes:

- The organizing principle for the Web layer (workflow-based vertical slices).
- The directory structure that realizes the principle.
- The three-tier sharing model for cross-workflow and cross-feature presentation components.
- The migration approach from the current flat view structure.
- The non-negotiable principles and anti-patterns that keep the architecture healthy as the codebase grows.

### 1.2 Scope

**In scope:**

- Web layer structural organization (folders, controllers, views, view models).
- Workflow boundaries within each feature.
- View sharing strategy (workflow / feature / global).
- Migration sequencing and per-feature workflow.
- Principles and anti-patterns.

**Out of scope:**

- Application, Domain, and Infrastructure architecture (owned by their respective documents and ADRs).
- **Routing configuration, view-location configuration, and framework-specific implementation mechanisms** (owned by Technical Design and the implementation itself).
- **Specific interface signatures, method bodies, class diagrams, or code samples** (owned by Technical Design).
- Security, authentication, and authorization mechanics (owned by Security Design).
- Client-side asset strategy, HTML patterns, and CSS (owned by Presentation Design).
- Test strategy and test case organization (owned by Test Strategy).

### 1.3 Precedence

Where this document contradicts an ADR, the ADR wins. Where it contradicts Presentation Design v1.0 §2–§4, this document wins (it supersedes those sections).

---

## 2. Core Principle: Workflow-Based Vertical Slices

### 2.1 The Principle

**The unit of organization in the Web layer is the business workflow — not the individual MVC action, and not the feature as a whole.**

A workflow is a distinct, coherent business process with:

- A specific role that performs it.
- A specific set of preconditions.
- A specific state transition or set of related transitions.
- A specific set of UI concerns (forms, validations, confirmations).
- A specific set of views and view models.

Actions within a workflow **change together** (same role, same state, same UI). Actions across workflows **do not**.

### 2.2 Why Workflow, Not Atomic Action

Three possible granularities were considered:

| Granularity | Description | Verdict |
|---|---|---|
| **Feature as whole** | One controller per feature, one view folder per feature | Rejected — controllers reach 450+ lines, mixing unrelated concerns |
| **Atomic action** | One folder and one controller per MVC action | Rejected — over-fragmentation; `Index`/`Details` share a concern; `AssignReviewer`/`ReassignReviewer` share preconditions |
| **Workflow** | One folder and one mini-controller per coherent workflow | **Accepted** — matches how the domain actually works |

### 2.3 Why Workflow, Not Aggregate

The domain's workflows share an aggregate (`Submittal`) but not a responsibility. Each workflow:

- Is performed by a **different role** (Submitter, Project Manager, Reviewer, System Administrator).
- Has **different preconditions** (submittal must be in specific status, caller must be assigned reviewer, etc.).
- Effects a **different state transition** (`Draft → Submitted`, `Submitted → UnderReview`, `UnderReview → AwaitingAcknowledgement`, etc.).
- Has **different UI concerns** (upload forms, dropdowns, decision forms, confirmation dialogs).

Aggregate-level cohesion is not controller-level cohesion. Grouping by aggregate produces fat controllers that mix unrelated concerns. Grouping by workflow produces cohesive controllers that match how the business actually operates.

### 2.4 Cohesion Over Line Count

**The design criterion is cohesion and responsibility — not line count.**

- A 120-line controller owning one workflow is **correct**.
- A 30-line controller that fragments a shared concern is **wrong**.
- A 450-line controller owning six unrelated workflows is **wrong**, but the fix is *separation of concerns*, not *line reduction*.

Line count is a symptom. Cohesion is the metric.

---

## 3. Directory Structure

### 3.1 Standard Structure

The structure is organized into three tiers. Each workflow inside a feature owns its controller, views, and view models. Shared presentation fragments sit in one of two shared tiers, depending on how many consumers they have.

```mermaid
flowchart TD
    subgraph FEATURE["Feature: Submittals"]
        direction TB
        READ["Read workflow<br/>Index, Details, DownloadDocument"]
        DRAFT["Draft workflow<br/>Create, AddDocument, RemoveDocument, Withdraw"]
        SUBMIT["Submission workflow<br/>SubmitInitial, SubmitRevision"]
        ASSIGN["Assignment workflow<br/>AssignReviewer, ReassignReviewer, ReturnBy"]
        DECIDE["Decision workflow<br/>RecordDecision"]
        CLOSE["Closure workflow<br/>Acknowledge, Abandon"]
        FSHARED["Feature-shared presentation<br/>_Shared"]
    end
    GSHARED["Global-shared presentation<br/>Shared/Views"]

    READ -.->|uses| FSHARED
    DRAFT -.->|uses| FSHARED
    SUBMIT -.->|uses| FSHARED
    ASSIGN -.->|uses| FSHARED
    DECIDE -.->|uses| FSHARED
    CLOSE -.->|uses| FSHARED
    FEATURE -.->|"only when used by 2+ features"| GSHARED
```

### 3.2 Naming Conventions

| Item | Convention | Rationale |
|---|---|---|
| **Workflow folder** | PascalCase, named after the workflow's primary action or concern | `Acknowledge/`, `SubmitRevision/`, `AssignReviewer/` |
| **Controller** | Named after the workflow concern | Distinguishes controllers by responsibility, not by aggregate |
| **Entry view** | Named `View` — never `Index` | Avoids `Index/Index` confusion; disambiguates when every action folder has a view file with the same name |
| **Partial view** | Prefixed with `_` | Distinguishes fragment from entry point |
| **View model** | Named after the feature and concern | Consistent with the workflow folder naming |

### 3.3 Exception: Actions That Don't Render a View

Some actions return data directly instead of rendering a view:

- A file-download action returning a file stream.
- Any future JSON endpoint.

**These actions do not require a folder, view, or view model.** They belong to a workflow (e.g., a document download belongs to the read workflow) but contribute only a controller action, not a view structure. This is an explicit exception, not a pattern flaw.

### 3.4 Folder Discovery — When a Sub-Folder Is Not Needed

A subfolder under `Views/` is created **only when the workflow has more than one view**. Single-view workflows put the file directly under `Views/`:

```mermaid
flowchart TD
    W["Workflow and its views"] --> Q{"Does the workflow<br/>have more than one view?"}
    Q -->|Yes| SUB["Group views in a sub-folder per action<br/>Example: Submittals read workflow<br/>(Index and Details)"]
    Q -->|No| FLAT["Place the single view directly<br/>in the workflow's view area<br/>Example: Acknowledge workflow"]
```

The rule: **sub-folders mirror actions that share a workflow. When a workflow produces exactly one view, its file sits directly under `Views/`.**

This keeps small workflows lightweight while preserving the naming convention for larger ones.

---

## 4. Three-Tier Sharing Model

### 4.1 The Three Tiers

| Tier | Location | Scope | Promotion bar |
|---|---|---|---|
| **Workflow slice** | `Features/{Feature}/{Workflow}/` | Default home for everything specific to one workflow | No bar — most code never leaves |
| **Feature-shared** | `Features/{Feature}/_Shared/` | Presentation fragments used by 2+ workflows **within** the feature | 2+ workflow consumers within the feature |
| **Global-shared** | `Shared/Views/` | Presentation fragments used by 2+ **features** | 2+ feature consumers AND no feature-specific logic |

### 4.2 Promotion Rule (Mechanical)

> **Lowest tier with 2+ actual consumers wins.**

This is a mechanical rule, not a judgment call. Once you know the consumers, the tier is determined:

- 1 consumer → stays in workflow slice.
- 2+ consumers within the same feature → promote to `Features/{Feature}/_Shared/`.
- 2+ consumers across different features → promote to `Shared/Views/`.

### 4.3 Never Promote Preemptively

"Promote on evidence, not prediction."

- Do not promote something because it "might be reusable later."
- Do not promote something because it "looks generic."
- Do not promote something because "another feature might need this someday."

A late promotion costs one file move. An early promotion costs permanent pollution of the higher tier — every future developer has to search `Shared/Views/` for fragments that only ever had one consumer.

### 4.4 Why `_Shared/` Is Load-Bearing

Without the middle tier, shared fragments either:

- Duplicate across workflow folders (wasteful, drift risk).
- Get promoted prematurely to `Shared/Views/` (pollutes the top tier).
- Leak across workflow folders (breaks isolation, creates hidden coupling).

`_Shared/` is the pressure relief valve that keeps the outer tier clean. It is **not a compromise** — it's an architectural tier that makes vertical slicing sustainable.

### 4.5 What `_Shared/` Contains

`_Shared/` contains **only genuine presentation fragments**:

- Shared partial views used by 2+ workflows within the feature.
- Shared view models used by 2+ workflows within the feature.
- No helpers that belong in the Application layer (see §5).
- No cross-feature concerns (those belong in the global shared tier).

`_Shared/` should feel **sparse** — a handful of files, not a dumping ground.

---

## 5. The Layer Question: `_Shared/` vs. Application

### 5.1 The Rule

**Before asking "where does the shared helper live?", ask "should this be Application?"**

Most "shared presentation helpers" are actually **application queries hiding in the wrong layer**.

### 5.2 Diagnostic Questions

For any candidate for `_Shared/`, ask:

1. **Is this a presentation concern, or an application/business concern?**
   - Presentation: formatting, markup, layout, view-specific composition.
   - Application: data retrieval, query composition, business logic orchestration.

2. **If it queries data, does the query belong in a query service?**
   - Yes → Application layer (e.g., "who can review in this project" belongs on a project query service, not a Web-layer helper).
   - No → stays as a presentation concern (maybe workflow slice, maybe `_Shared/`).

3. **If it formats data, is the formatting genuinely shared?**
   - Yes, 2+ workflows → feature `_Shared/`.
   - Yes, 2+ features → global `Shared/`.
   - No → stays in the workflow slice.

### 5.3 Worked Example: Reviewer Candidates

Consider a candidate-reviewers helper used by both the assign-reviewer and reassign-reviewer workflows. It queries users filtered by role and project membership, then formats the results for display.

It looks like a shared presentation helper. But look at what it actually does:

- **The query part** — "which active reviewers are members of this project" — is **application data retrieval**. It belongs on a project query service, not in a Web-layer helper.
- **The formatting part** — turning user records into display-ready items — is 2–3 lines of presentation mapping, inline in each controller.

**Neither workflow needs a shared helper.** Both call the same Application-layer method and format the results locally. No `_Shared/` file, no duplication. Cleaner than any of the three alternatives (duplication, `_Shared/`, injected Web service).

### 5.4 Consequence for the Web Layer

`_Shared/` should rarely contain **services** or **helpers** — mostly partial views. Any helper that queries data or orchestrates logic belongs in the Application layer, not `_Shared/`.

If `_Shared/` starts accumulating service classes, that's a signal:

- Either the concerns belong in Application (fix by moving them).
- Or the `_Shared/` scope is being interpreted too broadly (fix by promoting to global shared or returning to workflow slice).

---

## 6. Architectural Decisions

### 6.1 Routing — Attribute Routing

**All workflow actions use attribute routing** for URL stability independent of controller name.

URLs remain stable when:

- Controllers are renamed or regrouped.
- Workflows are merged or split.
- Feature boundaries are reorganized.

**Convention:** route names follow `{resource}/{identifier}/{action}` — the resource noun, the identifier, then the workflow verb. This produces resource-oriented, stable URLs that don't leak the internal controller organization.

**Rationale:** Without attribute routing, conventional routing ties URLs to controller names. When controllers are grouped by workflow, conventional URLs become user-hostile (controller name appears where a resource name should be). Attribute routing decouples the public URL contract from the internal organization.

**Implementation:** See Technical Design for the specific attribute syntax and route registration approach.

### 6.2 View Discovery — Explicit Mapping

**View resolution uses an explicit mapping from controller name to workflow folder**, not wildcard pattern-matching.

The mapping is versionable, reviewable, and fails loudly when a new controller is added without a corresponding mapping entry.

**Rationale:** Wildcard or pattern-matching mechanisms (e.g., "if controller starts with `Submittal`, look in the Submittals feature") are tempting but break silently when:

- Controllers are renamed.
- New workflows are added.
- Feature boundaries shift.

Explicit mapping is a one-line change per workflow — cheaper than debugging silent view-resolution failures months later.

**Implementation:** See Technical Design for the specific view-location mechanism (view location expander, explicit registration, or equivalent).

### 6.3 Principle: Architectural Decisions Are Explicit

Both routing and view discovery are **architectural decisions** — they shape how the Web layer's structure maps to URLs and to files. They are not implementation details.

Their *implementation mechanisms* are technical decisions (belong to Technical Design). Their *existence and shape* (attribute routing vs. conventional, explicit mapping vs. wildcard) are architectural.

---

## 7. Layer Integration

### 7.1 Dependencies

Workflow controllers depend on:

- **Application services** (write operations) for the feature.
- **Application query services** (read operations) for the feature.
- **Current user service** — for role checks and data scoping.
- **File storage service** — for document upload/download.

Workflow controllers do **not** depend on:

- The ORM context or any persistence-framework type.
- Repository interfaces.
- Other workflow controllers.
- Infrastructure concrete types (with the single documented exception of the authentication controller, which requires a concrete Infrastructure type due to framework integration — this exception is recorded in Security Design).

### 7.2 Query/Write Separation (ADR-0004 Amended)

Workflow controllers inject **both** the write service and the query service for their feature.

- **Write operations** (state transitions, mutations) go through the write service.
- **Read operations** (view data, dropdowns) go through the query service.

This preserves the amended ADR-0004 split without re-introducing the pre-amendment reads-and-writes coupling.

### 7.3 Data Scoping vs. Authorization

Workflow controllers perform **data scoping** (which rows to show, which dropdowns to populate) but **not authorization** (who may perform the operation).

- **Authorization** is enforced by controller attributes (coarse-grained) and Application services (defense-in-depth).
- **Data scoping** is a Web-layer concern for list views, dropdown population, and detail view access checks.

Data scoping is **not** a substitute for authorization. A workflow controller that returns 404 for non-members is performing data scoping; the workflow controller for a state-mutating action still validates the caller's authorization via the Application layer.

---

## 8. Migration Approach

### 8.1 Feature Order

| # | Feature | Rationale |
|:---:|---|---|
| 1 | **Submittals** | Hardest case — if it works here, everything else is trivial |
| 2 | **Companies** | Smallest non-trivial — confirms pattern scales down |
| 3 | **Projects** | Mid-complexity — nested tables, membership management |
| 4 | **Users** | Simple CRUD — confirms admin workflows |
| 5 | **SpecSections** | Simple CRUD |
| 6 | **Account** | Smallest — auth-adjacent |
| 7 | **Dashboard** | Composite view |
| 8 | **Home** | Trivial migration |

**Do not reorder.** Submittals-first is non-negotiable. Other features are trivial if Submittals succeeds.

### 8.2 Per-Feature Workflow

1. **Pilot one workflow on a source-control branch** — pick the simplest qualifying workflow.
2. **Move** the controller action, view, and view model into the new structure.
3. **Update** route declarations, view discovery configuration, and any references.
4. **Test the full end-to-end workflow** — the actual user flow, not just the pilot action.
5. **Merge or revert** the branch — source control gives clean reversibility.
6. **Replicate** across the remaining workflows in the feature.
7. **Run the reuse pass** — find partials used in 2+ workflows, promote to feature `_Shared/` or global shared.
8. **Commit as one change per feature** — atomic, verifiable, reversible.
9. **Deploy to staging**, verify end-to-end, then proceed to next feature.

**Do not start feature #2 until feature #1 is deployed and verified.**

### 8.3 Reversibility via Source Control

**Never duplicate code during the pilot.** Use a source-control branch.

Duplicate application code introduces:

- Ambiguous route registrations.
- Different behavior between original and experimental implementations.
- Confusion about authoritative state.

Source control gives clean reversibility without any of that.

### 8.4 Scope Discipline

**Migration is a structural move, not an improvement pass.**

Do not fix existing bugs, split existing view models, refactor existing services, or improve existing forms while migrating. Note improvements for later, then move on.

The only exception: if the existing view breaks due to migration (e.g., view discovery does not resolve a specific nested path), fix that specific issue.

---

## 9. Anti-Patterns

| Anti-Pattern | Why It's Wrong |
|---|---|
| **Splitting controllers by line count** | Cohesion is the metric, not line count. Splitting cohesive code produces fragmentation without improvement. |
| **Extracting shared helpers into `_Shared/`** | Most shared helpers belong in the Application layer. Ask "should this be Application?" before "where does the helper live?" |
| **Preemptively promoting to global shared** | Pollutes the highest tier. Promotes on prediction, not evidence. |
| **Duplicating during pilot** | Ambiguous routes, behavior drift, confusion about authoritative state. |
| **Extracting "while I'm here"** | Scope creep. Migration is structural, not improvement. |
| **Atomic-action slicing** | Over-fragmentation. `Index`/`Details` share a concern; `AssignReviewer`/`ReassignReviewer` share preconditions. |
| **One controller per feature** | 450-line controllers mixing unrelated concerns. The current anti-pattern this document supersedes. |
| **Conventional routing with controller-named URLs** | URLs collapse into controller names. Attribute routing is required for stable, resource-oriented URLs. |
| **Wildcard or pattern-matching view resolution** | Breaks silently when controllers are renamed or workflows are added. Explicit mapping is a one-line change per workflow. |
| **Returning 403 for workflow-state mismatches** | Users get 403 pages for normal workflow state (e.g., trying to acknowledge an already-closed submittal). Redirect to the detail view with a status message — the operation is invalid *right now*, not unauthorized. |

---

## 10. Stop Conditions

Any one of the following triggers a pause and review before continuing migration:

1. **Pattern breaks on a view that resists folder-per-workflow structure.**
   - Example: an action that returns JSON or a file download. These are explicit exceptions — not every action needs a folder.
   - If multiple views resist the pattern, the pattern needs adjustment.

2. **Reuse pass surfaces more than 3 promotions per feature.**
   - Signal of over-promotion pressure, or a feature that was doing too much before.
   - Review the 2+ consumers rule. Either evidence supports promotion or it doesn't.

3. **Migration takes more than 2 working days per feature.**
   - Signal of scope creep (doing more than migration), or the pattern fighting the code.
   - Pause and reassess: is this migration, or is it refactoring?

---

## 11. Non-Negotiable Principles

1. **Cohesion over line count.** The metric is "does this controller own one responsibility?" not "is it under N lines?"
2. **Ask "should this be Application?"** before asking "where does the shared helper live?"
3. **`_Shared/` is load-bearing.** It's an architectural tier, not a compromise.
4. **Lowest tier with 2+ consumers wins.** Mechanical promotion rule.
5. **Promote only on evidence.** Never preemptively.
6. **Attribute routing** for URL stability independent of controller names.
7. **Explicit view mapping over wildcard patterns.** Reviewable, versionable, fails loudly.
8. **Source-control branches for pilots** — never code duplication.
9. **Feature-by-feature, Submittals first, verify before proceeding.**
10. **Migration is not refactoring.** Structural moves only; note improvements for later.
11. **Workflow is the slicing unit.** Not atomic action, not whole feature.

---

## 12. Rejected Approaches

| Rejected | Reason |
|---|---|
| **Atomic-action slicing** (one folder per MVC action) | Over-fragmentation. `Index`/`Details` share a concern; `AssignReviewer`/`ReassignReviewer` share preconditions. |
| **One controller per feature** (current state) | Controllers reach 450 lines. Cohesion broken. |
| **Sub-concern split only** (3–4 controllers per feature, no view reorganization) | Solves controller size but not view organization. Misses co-location benefit. |
| **Duplicating during pilot** | Ambiguous routes, behavior drift, confusion about state. Source-control branches are correct. |
| **Preemptive promotion to global shared** | Pollutes the highest tier. |
| **Line count as splitting criterion** | Line count is symptom; cohesion is metric. |
| **Duplication instead of `_Shared/`** | Parallel evolution of related fragments. Worse than a small shared tier. |
| **Conventional routing** | User-hostile URLs that leak controller names. Attribute routing required. |
| **Wildcard view resolution** | Silent failures when controllers are renamed or workflows added. |

---

## 13. Relationship to Existing Documents

### 13.1 ADR-0013 (Modular Monolith with Namespace-Based Modules)

**Extends** ADR-0013 to the Web layer. The Web layer's feature folders mirror the module boundaries. This document refines that refinement: within each feature, workflow slices are the organizing unit — not a single flat folder.

### 13.2 ADR-0015 (Server-Rendered MVC with Razor Views)

**Refines** how views are organized. ADR-0015 chose server-rendered MVC as the delivery model; this document specifies how the views within that model are structured. No deviation from the ADR's decision.

### 13.3 ADR-0004 (Feature-Based Application Services, amended)

**Respects** the amended reads-vs-writes separation. Workflow controllers inject both the write service and the query service for their feature.

### 13.4 ADR-0001 (Layered Architecture)

**Respects** the Presentation → Application dependency. Workflow controllers depend on Application contracts only — no persistence-framework types, no repositories, no Infrastructure concrete types (with the documented authentication exception).

### 13.5 Presentation Design v1.0

**Supersedes** §2 (folder structure), §3 (controller design), and §4 (view organization). Presentation Design v1.1 should be updated to reference this document for structure and retain its other sections (HTML patterns, client-side assets, anti-forgery, error page design).

### 13.6 Technical Design

**Defers to** Technical Design for all implementation mechanisms:

- Specific route attribute syntax and route registration approach.
- Specific view-location mechanism (view location expander, explicit registration, or equivalent).
- Controller base classes, dependency injection registration, and framework configuration.
- View model inheritance hierarchies and mapping conventions.

This document defines **what** the Web layer's architecture is and **why**. Technical Design defines **how** it is realized.

### 13.7 ADR Required

This document requires **a new ADR** — "Vertical Slice Organization for the Web Layer" — recording:

- The context (oversized controllers, mixed concerns, cohesion breakdown).
- The decision (workflow-based vertical slices).
- The rejected alternatives (atomic-action slicing, one controller per feature, sub-concern split).
- The consequences (more files, workflow folder depth, attribute routing requirement).

The new ADR is the source of explanation. This document is the detailed specification. Future readers should consult the ADR first, then this document for architectural details, then Technical Design for implementation specifics.

---

## 14. Conclusion

The Web layer's architecture is the workflow-based vertical slice. Workflow — not atomic action, not whole feature — is the natural unit of organization because the domain's workflows share an aggregate but not a responsibility.

Three decisions make this work:

1. **Slice by workflow, not by action.** Actions within a workflow share role, state, preconditions, and change together. Actions across workflows don't.
2. **Three-tier sharing** (workflow → feature `_Shared/` → global shared). Promotion is mechanical: lowest tier with 2+ consumers.
3. **Ask "should this be Application?" before `_Shared/`.** Most shared helpers are application queries in disguise.

Everything else — attribute routing, explicit view mapping, pilot approach, feature ordering, migration discipline — is architectural execution of these three principles, with implementation specifics deferred to Technical Design.

The architecture matches the domain. Start with Submittals, pilot the simplest workflow on a branch, verify the full workflow, then replicate.

**The next document to update is Presentation Design v1.1** (referencing this document for structure), followed by a new ADR — "Vertical Slice Organization for the Web Layer" — recording the reasoning.

---

*End of Web Layer Architecture Design Document.*
