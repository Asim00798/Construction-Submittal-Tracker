# ADR-0018: Exceptions over Result Pattern for Error Handling

| Field | Value |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-01 |
| **Decision type** | Architecture |
| **Scope** | How the application signals and propagates operation failures |
| **Related** | ADR-0001, ADR-0004, ADR-0005 |

---

## Context

The application must decide how operations signal failure: exceptions, or a `Result<T>` return type carrying success/failure state. Both are common in .NET codebases; both are defensible. They impose different shapes on every call site, every test, and the Web layer's error handling.

Three considerations drive the choice in this project:

1. **The Domain already throws.** Domain Model §6.3 states: *"Every failed precondition throws a domain exception identifying the rule violated."* Domain entities throw `InvariantViolationException`, `InvalidStateTransitionException`, and `PreconditionFailedException`. That decision is not in scope here; it's a settled domain decision.

2. **The Web layer maps exceptions to HTTP in one place.** Architecture §7.2 defines a single mapping: `DomainException` → 400, `NotFoundException` → 404, `AuthorizationException` → 403, `ConcurrencyConflictException` → 409, unmapped → 500. One global exception handler, one place to reason about HTTP status codes.

3. **ADR-0004 rejects framework indirection.** Its principle — *"direct, visible code over framework indirection"* — applies to error handling as well: a named exception type is more traceable than a `Result<T>.Error` string or enum carrying an unstated classification.

---

## Decision

**Failures are signaled by exceptions, not by `Result<T>`.**

- **Domain methods throw** domain exceptions on invariant violations and precondition failures.
- **Application services propagate domain exceptions** without catching or re-wrapping them. They throw application exceptions (`NotFoundException`, `ConflictException`, `AuthorizationException`, `ConcurrencyConflictException`) for non-domain failures.
- **Controllers do not catch exceptions.** They let them propagate to a single Web-layer exception handler middleware, which maps exception types to HTTP status codes per Architecture §7.2.
- **No `Result<T>` wrapper** is used in the Domain, Application, or Web layers.

### Rejected Alternative — Result Pattern

Return `Result<T>` from operations instead of throwing. Callers check `IsSuccess` before using `Value`.

**Rejected** for three concrete reasons:

1. **It fights the Domain.** If the Domain throws and Application wraps every domain call in `try/catch` to convert to `Result.Failure(...)`, every service method gains boilerplate that provides no value — the exception already carried the same information the `Result` would.

2. **It scatters HTTP mapping.** With exceptions, one middleware maps N exception types to HTTP in one place. With `Result`, every controller action branches on `IsSuccess` and reclassifies the failure — the mapping lives in N controllers and drifts.

3. **It adds a second control-flow channel.** A method either returns a value or throws. Introducing `Result` means every call site must ask "is this a throwing method or a returning one?" — an ambiguity the current design does not have.

### When `Result` Would Be Better (Not Applicable Here)

`Result` earns its cost when **all** of the following hold:

- The Domain itself returns results (functional-style domain).
- Expected failures are numerous and named (not "an invariant was violated" but "the email is invalid", "the code is already taken", "the state is wrong").
- Callers commonly branch on failure reason.
- The codebase accumulates errors rather than short-circuiting on the first.

None apply. The domain throws, failures are exceptional, and controllers map once at the edge.

---

## Consequences

**Positive**

- One error-handling mechanism across Domain, Application, and Web.
- Controllers stay thin — no `IsSuccess` branching on every action.
- HTTP status mapping is centralized in one middleware.
- The Web exception handler is the only code that reads exception types.

**Negative**

- Operations that legitimately have multiple failure modes (e.g., "not found" vs. "conflict" vs. "validation") are expressed as distinct exception types, not as values — slightly higher cognitive load for a reader enumerating failure paths.
- Testing error paths requires `Assert.Throws<T>` rather than asserting on a returned `Result`. Both are standard; neither is objectively better.

**Neutral**

- `Result` is a legitimate pattern. It's simply not the pattern this codebase chose.

---

## Revisit When

- The Domain transitions to a functional style where results, not exceptions, are the norm.
- A non-Web surface (background processor, API, gRPC service) needs error handling that can't use HTTP mapping — a return-based surface may reintroduce `Result` at that boundary while keeping exceptions internally.
- The exception taxonomy grows beyond ~5 types and their handling becomes difficult to reason about as a single set.

None are currently active.

---

## Related Decisions

- **ADR-0001** — Layering and domain purity (Domain throws; Application propagates; Web maps).
- **ADR-0004** — Direct, visible code over framework indirection (applies to error signaling as well as dispatch and mapping).
- **Architecture Design §7.2** — Exception → HTTP mapping table.
- **Domain Model §6.3** — Domain exceptions thrown on invariant violation.
- **Application Design §3.4** — Application-layer propagation without re-wrapping.
