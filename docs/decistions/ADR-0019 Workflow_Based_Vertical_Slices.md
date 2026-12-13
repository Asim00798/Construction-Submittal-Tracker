# ADR-0019: Workflow-Based Vertical Slices for the Web Layer

| Field | Value |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-13 |
| **Decision type** | Architecture |
| **Scope** | Web-layer organization — folders, controllers, views, view models |
| **Related** | ADR-0001, ADR-0004, ADR-0013, ADR-0015, ADR-0017 |

---

## 1. Context

`SubmittalsController` reached 450 lines owning 15+ actions with only one thing in common: they touched the Submittal aggregate. But aggregate cohesion isn't controller cohesion. Those actions belong to different roles (Submitter, PM, Reviewer), have different state preconditions, produce different transitions, and share almost nothing at the code level. A developer working on decision recording had to scroll past reviewer assignment, file upload, and submission logic to find the method they cared about.

The Application layer already organized by workflow — `ISubmittalsService.SubmitInitialRevisionAsync`, `.AssignReviewerAsync`, `.RecordDecisionAsync` are each one workflow's entry point. The Web layer that consumes these services should mirror that organization, not flatten it back into one controller per aggregate.

---

## 2. Decision

The organizing unit for the Web layer is the **workflow** — a coherent business process performed by one role, with one set of preconditions, one state transition, and one set of UI concerns.

Each workflow gets:

- **One controller** — `{Feature}{Workflow}Controller`.
- **One folder** — `Features/{Feature}/{Workflow}/` containing the controller, its view models, and its views.
- **One class-level authorization policy** — matching the workflow's role.
- **One namespace** — matching the folder path, driving the view-location expander.

**Examples:**

| Workflow | Controller | Policy |
|---|---|---|
| Create company | `CompaniesCreateController` | Admin |
| Assign/reassign reviewer | `SubmittalAssignReviewerController` | PM |
| Record decision | `SubmittalRecordDecisionController` | Reviewer |
| Acknowledge/abandon | `SubmittalClosureController` | Submitter |

**Rejected:** one controller per feature (450-line controllers), one controller per action (over-fragmentation), sub-concern split with flat views (misses view co-location).

---

## 3. Alternatives Considered

| Alternative | Why rejected |
|---|---|
| **One controller per feature** | 450-line controllers mixing unrelated concerns; authorization granularity tied to feature granularity; no signal for which view model belongs to which workflow. |
| **One controller per atomic action** | `Index` and `Details` share a concern; `AssignReviewer` and `ReassignReviewer` share ~80% of preconditions. Splitting duplicates that logic. |
| **Sub-concern split, flat views** | Solves controller size, not view organization or view-model discovery. The vertical slice is strictly better. |

---

## 4. Rationale

- **Cohesion over aggregate size.** A 120-line controller owning one workflow is correct. A 450-line controller owning six unrelated workflows is wrong — and the fix is separation of concerns, not line reduction.

- **Mirrors the Application layer.** Workflow controller → workflow Application-service method → domain transition, one-to-one. Traceability from Scenario Catalog → Web controller → Application service → domain method without a pivot.

- **Per-workflow authorization.** `[Authorize(Policy = "Submitter")]` on `SubmittalSubmitController`, `[Authorize(Policy = "Reviewer")]` on `SubmittalRecordDecisionController`. Business rule to policy to code, direct line. No per-action overrides.

- **Namespace-driven view discovery.** `SubmittalTracker.Web.Features.Submittals.AssignReviewer` → `/Features/Submittals/AssignReviewer/Views/`. Zero per-controller view registration. Adding a workflow means adding a controller in the right namespace; views resolve automatically.

- **Isolation of change.** Changing "Record Decision" touches only the `RecordDecision/` folder. Two developers working on "Assign Reviewer" and "Record Decision" simultaneously merge cleanly.

---

## 5. Consequences

**Positive**

- Cohesive controllers.
- Views and view models co-located with their controller.
- Per-workflow authorization.
- Namespace-to-folder correspondence enforceable by architecture tests.
- Parallel development without merge conflicts.
- Direct traceability from business scenario to code.

**Negative**

- More files (8 Submittals controllers instead of 1 — total code roughly unchanged, file count higher).
- Deeper folder paths (5 levels to a view file).
- Attribute routing required for URL stability.
- Cross-workflow links require explicit `asp-controller` — see §5.1.

### 5.1 Known Failure Mode: Cross-Workflow Links

The most common bug class in this codebase has been broken `<a asp-action="Details">` links. `AnchorTagHelper` resolves `asp-action` against the current controller — after the workflow split, every cross-workflow link must explicitly specify `asp-controller`.

**Mitigation:** discipline rule (always specify `asp-controller` when the target action is not on the current controller). Enforcement could be added via a Razor analyzer or a rendered-HTML integration test — not currently implemented. Recorded here so future maintainers understand: the workflow split trades controller-level cohesion for link-discipline.

---

## 6. Revisit When

- A workflow grows past ~8 actions — split into two workflows. (No workflow currently exceeds 4.)
- Two workflows prove to always change together across 5+ commits — merge them.
- A cross-cutting role workflow emerges that doesn't fit `Features/{Feature}/{Workflow}` — would suggest role-based organization instead.
- The cross-workflow link bug class becomes unmanageable — the analyzer or test becomes a requirement, not a recommendation.
- The team adopts Minimal APIs or endpoint routing instead of MVC controllers — different organizing unit needed.

None currently active.

---

## 7. Summary

The Web layer is organized by workflow, not by feature, aggregate, or atomic action. Each workflow is one folder, one controller, one authorization policy, one namespace — driving view discovery automatically. The trade is more files, deeper paths, and a strict link-discipline for cross-workflow navigation, in exchange for cohesive controllers, co-located views, per-workflow security, and tractable change.

Structurally parallel to ADR-0017 at the Domain layer: one aggregate → multiple concern slices — partial classes there, workflow folders here.
