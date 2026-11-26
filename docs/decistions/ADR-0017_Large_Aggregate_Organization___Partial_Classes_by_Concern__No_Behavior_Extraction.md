# ADR-0017: Large Aggregate Organization — Partial Classes by Concern, No Behavior Extraction

Status: Accepted
Date: 2026-11-19
Decision type: Architecture
Scope: How a domain aggregate root is organized across files when it grows beyond a manageable single file, and what NOT to do to reduce its size
Decision drivers:
- A rich aggregate root (Submittal) exceeds a comfortable single-file size (~700 lines) as its lifecycle, guards, and audit methods accumulate
- ADR-0001 forbids named domain services; ADR-0011 requires audit records to be created inside domain methods
- Domain Model §2.2 states the domain uses no aggregates/aggregate-roots terminology, but entity-owned behavior is the mechanism by which invariants are enforced
- Code review navigability and diff-review scope degrade with a single monolithic file
Related: ADR-0001, ADR-0011, ADR-0016, Domain Design v1.0 §4.1 (EC-08), Domain Model v1.1 §2.2, §6.4

## Context

The `Submittal` aggregate root is the domain's central entity. It owns the full submittal lifecycle — construction and initial revision seeding, submission, reviewer assignment, decision recording, acknowledgement, Return-By management, and voluntary termination — plus the guards that enforce each transition and the state-machine machinery that records every status change as an audit record.

ADR-0001 places all submittal business rules inside the entity. ADR-0011 places audit-record creation inside the entity method that triggers the transition. Domain Model §2.2 explicitly excludes named domain services. Domain Design EC-08 treats behavior-heavy entities as the intended shape of the domain, not a smell. Together these four constraints mean the aggregate's surface area grows with the domain, not with a design choice.

As the aggregate grew past ~400 lines and then ~700, three practical costs emerged:

1. **Navigation cost.** Reaching a specific guard — e.g., `EnsureDecisionCanBeRecorded` — requires scrolling through unrelated concerns. Two thirds of the file is context the reader doesn't need for any single operation.
2. **Diff-review scope.** A one-line change to the review cycle appears in the same file as submission, termination, and Return-By logic. Reviewers cannot scope their attention to the area that changed.
3. **Temptation to over-split.** The obvious response — extract guards into a `SubmittalRules` helper, or split the aggregate into `Submittal` + `SubmittalWorkflow` — is directly contradicted by ADR-0001 and ADR-0011. Without an explicit pattern, each code review re-litigates the question.

The question this ADR answers: **how is a large aggregate root organized across files, without extracting behavior out of the aggregate?**

## Decision

We will organize large aggregate roots into **partial classes split by concern**, and we will **not** extract aggregate behavior into domain services, helper classes, or separate aggregate roots.

The rules:

1. **The aggregate is one type.** A single C# class, declared `partial` when it spans multiple files. The compiled type is identical to a single-file declaration. No interfaces are extracted for "the workflow parts." No inheritance hierarchy. No composition delegation to sibling classes.

2. **The shell file holds identity and construction.** `<Aggregate>.cs` contains: fields, properties, constructors, the static `Create` factory, and any resolution machinery for the aggregate's own collection (e.g., `CurrentRevision` and its helpers). It does not contain business workflows or guards.

3. **Workflow files are split by concern, not by size.** Each partial file groups a coherent lifecycle concern — submission, review cycle, return-by management, termination, state-machine machinery. A method goes into the file whose concern matches the operation's *reason to exist*, not into the file whose name matches a word in the method signature.

4. **Guards live with the operations they guard.** `EnsureDecisionCanBeRecorded` lives in `Submittal.Review.cs` next to `RecordDecision`, not in a separate `Submittal.Guards.cs`. A file that groups guards by name (`Ensure*`) rather than by concern is splitting on spelling, not on cohesion.

5. **Helpers live with their caller, not with their noun.** `CreateNextRevision` is called only by `SubmitSubsequentRevision` — both live in `Submittal.Submission.cs`. A method whose name contains "Revision" does not thereby belong in `Submittal.Revision.cs`; the file's scope is determined by caller cohesion, not by name matching.

6. **The primary declaration is named `<Aggregate>.cs` and carries the base type.** Partial declarations in other files omit `: BaseEntity` (or other base types) to avoid duplicate declaration. The primary file's XML `<remarks>` lists the companion files.

7. **The split applies only when justified by size.** A small aggregate (e.g., `Project`, `User`, `ResponsibleCompany` at ~150 lines) remains a single file. The pattern is not applied uniformly to every aggregate. The threshold is judgment-based: typically once the aggregate exceeds ~400 lines and individual concerns occupy more than 100 lines each, the split pays for itself.

8. **Tests and EF configurations are unaffected.** The split is a file-organization decision. No public surface changes, no configuration changes, no test changes are required to apply it — and if any are, the split was implemented incorrectly.

Example: the `Submittal` aggregate splits into seven files:

| File | Concern |
|---|---|
| `Submittal.cs` | Fields, properties, constructors, factory |
| `Submittal.Revision.cs` | Current-revision resolution, initial-revision seeding |
| `Submittal.Submission.cs` | Submit, AddDocument, RemoveDocument, revision-creation helpers |
| `Submittal.Review.cs` | AssignReviewer, ReassignReviewer, RecordDecision, Acknowledge |
| `Submittal.ReturnBy.cs` | Planned Return-By date, Return-By override |
| `Submittal.Termination.cs` | Withdraw, Abandon |
| `Submittal.StateMachine.cs` | TransitionTo, GetTargetStatus, CloseIfTerminalStatus |

**Rejected variants** for the concrete scenario: a single 700-line file (the previous shape — rejected on navigation and diff cost); a `SubmittalRules` static class holding all guards (rejected — see §5.1); a two-aggregate split `Submittal` + `SubmittalWorkflow` (rejected — see §5.2); a `Submittal/` feature folder holding all files (rejected — see §5.3).

## Alternatives Considered

### 5.1 Extract guards into a `SubmittalRules` static class

Move the ~17 `Ensure*` methods into a separate static class, leaving `Submittal` with properties and the public operations. Motivations: reduce class size, group business rules in one place, make them independently testable.

**Not chosen.** Three problems:

- **The guards are the business rules.** ADR-0001's central argument is that a domain's rules live inside the entity that owns them. Moving them out is the "business logic scatters" failure mode the ADR is designed to prevent — the rules would live partly in `Submittal` (the operation bodies) and partly in `SubmittalRules` (the preconditions). The reader of `RecordDecision` would need to open two files to see whether a decision is permitted.
- **Guard extraction forces parameter explosion.** A guard like `EnsureDecisionCanBeRecorded` reads `Status`. Extracted, it becomes `EnsureDecisionCanBeRecorded(SubmittalStatus status, Review? review, Guid callerId, ...)`. The number of parameters grows with the number of properties the guard consults, which for a rich aggregate is most of the aggregate's state. The extracted version is harder to read than the inline version, not easier.
- **Static extraction breaks polymorphism and inheritance.** Future requirements (e.g., a specialized submittal type with additional guards) would require either virtual method overrides — impossible on a static class — or a strategy pattern, adding a new abstraction layer for a benefit the current design doesn't need.

The cost the ADR accepts instead — file size — is addressable by partials without touching the aggregate's identity or visibility rules.

### 5.2 Split the aggregate into `Submittal` + `SubmittalWorkflow` (or similar)

Break the aggregate into a data entity (`Submittal`) and a workflow class (`SubmittalWorkflow`) that owns the operations. Motivations: separate "state" from "behavior"; make each class smaller; introduce a clear service boundary within the domain.

**Not chosen.** This is the alternative most frequently proposed when reviewers see a 700-line entity, and it is the alternative most directly prohibited by the project's own decisions:

- **It fragments the state machine.** Every transition method must be able to read `Status` and mutate it atomically with an audit-record append. Splitting into two types forces either a return-value choreography (`SubmittalWorkflow.RecordDecision(submittal, ...)` returns a new `Status` that the caller then applies — violating atomicity) or a shared internal helper accessible to both types (reintroducing the coupling the split was meant to eliminate).
- **It breaks ADR-0011.** Audit records are created inside the domain method that triggers them, as part of the same operation. If `SubmittalWorkflow` creates the `StatusTransition`, that's the application-layer-audit failure mode ADR-0011 exists to prevent — just moved into a helper class instead of into the app service. If `Submittal` creates it, `SubmittalWorkflow` calls back into the entity, and the split hasn't achieved anything.
- **It violates Domain Model §2.2.** The model explicitly excludes named domain services. `SubmittalWorkflow` is a named domain service under a different name.
- **It breaks `TransitionTo`.** The pattern is one method, called from every operation, that both appends the audit record and mutates `Status` in one step. Splitting the class means `TransitionTo` must be callable from both types or duplicated.

ADR-0001 §5.1 rejected N-Tier for the same structural reason — it separates behavior from data. Splitting the aggregate is N-Tier within the domain.

### 5.3 Group the partial files in a `Submittal/` folder

Create `Domain/Submittals/Entities/Submittal/` and place `Submittal.cs`, `Submittal.Review.cs`, etc., inside it. Motivations: visually group the files in the solution explorer; parallel the pattern used for `Audit/`, `Reviews/`, and `Revisions/` subfolders.

**Not chosen.** Two reasons, one of which is a hard compiler constraint:

- **Namespace collision.** The project maps folder → namespace (`Domain/Submittals/Entities/Revisions/` → `SubmittalTracker.Domain.Submittals.Entities.Revisions`). A `Submittal/` folder would create the namespace `SubmittalTracker.Domain.Submittals.Entities.Submittal`, which collides with the class name `Submittal` and forces the partial parts into a different namespace from `Submittal.cs` — which does not compile. Partial declarations must share namespace and assembly. The folder either has to declare itself into the parent namespace (folder and namespace then disagree, which is worse than either alternative) or the class name has to change.
- **The `Submittal.` prefix already provides the grouping.** All seven files sort adjacently in every file picker, `git diff` output, and `ls`. Visual nesting — if desired — is available through IDE file nesting (`.filenesting.json` in Visual Studio, "Nested files" in Rider) without any change on disk.

The subfolders `Audit/`, `Reviews/`, and `Revisions/` are not comparably precedent: they contain *different entity types*, not the same type split across files. They group by type, not by concern.

### 5.4 Leave the aggregate as one file

Keep `Submittal.cs` at ~700 lines. Motivations: no refactor cost, all code in one place, no risk of partial-declaration drift.

**Not chosen.** Two costs outweigh the simplicity:

- **Reading `Submittal.cs` to answer a specific question** ("what does `RecordDecision` require?") requires scanning past five unrelated concerns. IDEs provide folding and navigation, but they don't tell the reader which sections are unrelated.
- **A PR that changes the review cycle** appears as a diff in `Submittal.cs` alongside submission, termination, and return-by code. Reviewer attention is not naturally scoped.

A single file is *correct* for a small aggregate. It's not correct for one whose length is driven by orthogonal concerns rather than by a single complex concern. `Project` (150 lines) stays in one file. `Submittal` does not.

## Rationale

The four decisions above (ADR-0001, ADR-0011, Domain Model §2.2, Domain Design EC-08) constrain the shape of the aggregate in ways that make the alternative "reduce the aggregate's surface" unavailable. The aggregate cannot be smaller in behavior; it can only be clearer in presentation. Partial classes are the one mechanism that lets the file organization adapt to the behavioral surface without touching the class's identity, visibility, public API, or configuration.

The split respects the constraints that were making the file large in the first place:

- **ADR-0001** — the domain's rules remain inside the domain. Guards stay co-located with operations. The partial split relocates them within the same class, not out of it.
- **ADR-0011** — audit records remain inside the domain methods. `TransitionTo` (in `Submittal.StateMachine.cs`) is still called from every transition method with the same signature; the split doesn't change which layer creates the audit record.
- **Domain Model §2.2** — no domain service is introduced. The aggregate is still one class; the split is file-level only.
- **Domain Design EC-08** — the aggregate remains a rich entity with behavior. Splitting into partials is a file-organization decision, not a behavior-extraction one.

The threshold rule (rule 7) is what keeps this from becoming a uniform pattern. A partial split for a small aggregate would be visual noise — seven files for a class that fits comfortably in one. The pattern earns its keep only when the aggregate's size makes navigation and diff review genuinely worse. That judgment is made at the moment of the split, not by a fixed line-count rule.

## Consequences

### Positive

- **Navigability.** A reader who wants to understand the review cycle opens `Submittal.Review.cs` and reads one concern end-to-end without scrolling past submission, termination, or return-by code. The shell file remains small and readable as the aggregate's identity-and-construction surface.
- **Diff-review scope.** A PR that changes one workflow shows changes only in that workflow's file (plus the shell, if properties changed). Reviewers can scope attention to the changed file without scanning a 700-line diff.
- **Cohesion by concern, not by name.** Splitting by workflow (submission, review, termination) mirrors the reader's mental model. The alternative — splitting by member name (`Ensure*` methods in one file, `Transition*` methods in another) — would group code that has nothing to do with each other.
- **Public surface unchanged.** Tests, callers, EF configurations, and downstream application services see no difference. The split is provably behavior-preserving if the domain has unit tests, and can be committed before or after the first vertical slice without coordination.
- **Contract with the future.** The pattern is stated; the next code review that asks "why seven files?" has an answer with an ADR number, not an implicit convention.

### Negative

- **Two-file reads for cross-cutting operations.** A reader tracing "how does `RecordDecision` work?" reads `Submittal.Review.cs` for the operation and `Submittal.StateMachine.cs` for the `TransitionTo` machinery it calls. The IDE's F12/Go-to-Definition covers this, but it's one hop more than a single-file design.
- **Discipline required.** Partial classes permit any part to reference any private member. Nothing at the compiler level prevents a partial from becoming "the second dumping ground" once the class is split. Mitigation: code review verifies that each partial contains only its declared concern; the split's own stated rules (rules 3–5 above) are the test for placement.
- **Diff-history splitting.** `git blame` and `git log --follow` on the aggregate now point to multiple files. A reviewer investigating "when did the decision guard change?" needs to look at `Submittal.Review.cs`, not `Submittal.cs`. Mitigation: the file names are self-describing, so the search path is short.
- **Not uniform across aggregates.** `Project`, `User`, and `ResponsibleCompany` remain single-file. The codebase has one aggregate organized across seven files and three organized across one. Mitigation: rule 7 states the threshold; the asymmetry is correct, and a comment in each single-file aggregate's XML doc can note "single file — aggregate size below split threshold" if the asymmetry proves confusing in practice.

## Revisit When

- **The aggregate exceeds ~1000 lines even after the split.** At that point the aggregate's behavioral surface is the problem, not its file organization — re-examine whether a boundary exists that's currently being crossed (e.g., a lifecycle concern that should be a separate aggregate, or a responsibility that's over-assigned to the aggregate).
- **A second aggregate of comparable size appears.** If `Project` or `Project` + `ProjectWorkflow` grows past the threshold, verify that the split pattern applied to `Submittal` also applies cleanly to the second aggregate. If it doesn't — if a second aggregate has a fundamentally different shape that the pattern doesn't fit — that's evidence the pattern is too narrow to survive as a domain-wide rule.
- **Testing becomes harder because members are spread across files.** If a test class for the aggregate routinely opens five files to understand one use case, the split's navigation benefit has inverted. Investigate whether the test design can be scoped to individual concern files (`SubmittalReviewTests.cs`, `SubmittalSubmissionTests.cs`), rather than the split being undone.
- **A second deployment surface emerges** (an API, a background processor). If the aggregate is consumed by multiple hosts with different needs, the split's "one aggregate, one class" constraint stays valid, but the naming conventions (`Submittal.Submission.cs` vs. `<Host>Submission` partials) may need reconsideration.
- **Code review shows members drifting into wrong files.** If `Submittal.Review.cs` starts containing submission or termination helpers, the split's stated rules are being ignored in practice. This is a discipline failure, not a design failure — but it indicates the pattern needs a stronger enforcement mechanism, or additional training, or both.

None of these triggers are currently active.

## Related Decisions

| Relationship | ADR |
|---|---|
| Establishes the layered structure within which this split operates | ADR-0001 — Layered Architecture with Domain-Centric Dependency Flow |
| Establishes that domain entities are also persistence entities; the split does not change the persistence entity shape | ADR-0002 — Unified Domain and Persistence Model |
| Establishes that audit records are created inside domain methods; the split keeps that constraint intact | ADR-0011 — Audit Records Inside Domain Methods |
| Establishes the persistence-access pattern the aggregate uses | ADR-0003 — Application-Owned Persistence Contracts |
| Establishes the service-side shape that is the counterpart to this ADR (application services split by sub-concern, not by partial class) | ADR-0004 — Feature-Based Application Services |
| Establishes audit payload composition in join tables; guards for the co-located entity types this ADR references | ADR-0016 — Audit Payload in Join Tables |

## Open Questions

None.

---

**End of ADR-0017.**
