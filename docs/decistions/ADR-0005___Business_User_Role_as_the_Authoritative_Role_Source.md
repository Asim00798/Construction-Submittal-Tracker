# ADR-0005: Business User.Role as the Authoritative Role Source

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Where the authoritative role for each user lives, and how authorization reads it  
**Related:** ADR-0001, ADR-0006

**Decision drivers:**

- The business model defines a single role per user as a domain concept.

- Authorization must have exactly one source of truth for a user's role.

- Role assignment must not drift between two stores.

## Context

[ASP.NET](https://asp.net/) Core Identity provides a native role system: an AspNetRoles table, an AspNetUserRoles join table, UserManager.AddToRoleAsync, and ClaimsPrincipal.IsInRole for authorization. The project also has a business User entity with a Role property, defined by the domain model as a single-valued enum (Submitter, ProjectManager, TechnicalReviewer, SystemAdministrator) with the invariant that each user holds exactly one role.

Two candidate sources of truth exist. This ADR decides which.

## Decision

**The business** User.Role **property is the sole authoritative source of a user's role.** [ASP.NET](https://asp.net/) Core Identity's role system is not used.

Five rules:

1.  **No Identity roles.** AspNetRoles and AspNetUserRoles are not populated, not queried, and not referenced. UserManager.AddToRoleAsync and UserManager.GetRolesAsync are never called.

2.  **Authorization reads the business role.** Authorization policies resolve the current user's role through ICurrentUserService, which loads the business User entity and reads its Role property. Policies do not call ClaimsPrincipal.IsInRole.

3.  **Role is a single value.** The domain model enforces exactly one role per user — the business User.Role is a non-nullable enum. This matches the business model and cannot be represented accurately in Identity's many-to-many role model without a convention.

4.  **Role is immutable.** The domain forbids changing a user's role after creation (BM §7.4: a different role requires a new account). The business User.Role participates in this constraint structurally; Identity roles are mutable by default and would require additional enforcement.

5.  **No synchronization exists.** Because there is exactly one source of truth, no code path keeps two role stores in sync.

**Rejected variants:** Identity roles as authoritative (requires mapping "one role per user" onto Identity's many-to-many model, and ties the domain's role concept to a framework concept); both synchronized (dual source of truth, with silent divergence when a sync step fails); role as a custom claim on the Identity user (a login-time snapshot, not the current value, and the same divergence risk as synchronized stores).

## Alternatives Considered

**Identity roles as authoritative**

Use [ASP.NET](https://asp.net/) Core Identity's native role system as the source of truth. Migrate User.Role to AspNetUserRoles; remove the business role property.

**Not chosen.** Three problems:

- **Model mismatch.** Identity's role model is many-to-many: a user can have zero or more roles. The business model requires exactly one. Representing "one role per user" in Identity requires a convention (always exactly one) that the framework does not enforce — the constraint becomes an assumption held by convention rather than by type.

- **Domain purity.** User.Role is a business concept. Moving it into Identity's tables ties the concept to a persistence framework, which ADR-0001's framework-free rule (extended to Application by ADR-0003) is designed to prevent.

- **Immutability burden.** Identity roles are mutable by default. The business model's rule that role is immutable after creation (BM §7.4) would have to be enforced by additional code around AddToRoleAsync/RemoveFromRoleAsync, rather than by the domain's own structure (no method exists to change role, private setter, immutability invariant).

**Both stores, kept synchronized**

Business User.Role remains authoritative for domain purposes; Identity roles are also populated for framework authorization. A synchronization step keeps them consistent.

**Not chosen.** Two sources of truth always leave a "which one wins when they disagree" question. Synchronization introduces three costs that outweigh the benefit:

- **The sync mechanism itself** — either a transaction updates both stores (coupling the domain transaction to Identity's tables), or a background job reconciles them (excluded by ADR-0008), or the sync is done manually and can be forgotten.

- **Silent divergence** — if a sync operation fails, one store updates and the other does not. Authorization reads one, domain logic reads the other. The failure surfaces only after a user's access behaves unexpectedly.

- **Extra work for zero functional gain** — the second store provides no capability the business role does not already offer.

**Role as a custom claim on the Identity user**

Store the role as a custom claim (ClaimTypes.Role or a project-specific claim type) issued at login.

**Not chosen.** Claims are a *snapshot* of the user's role at login, not a query of the current role. If a role were ever changed (the model forbids this in v1, but the constraint is now baked into a claim rather than enforced structurally), a re-login would be required for the change to take effect. The claim approach also duplicates the role across two stores (the User table and the cookie's claims collection) — the same divergence risk as synchronized stores, plus login-time staleness.

## Rationale

The business model defines role as a domain concept: a single-valued, immutable attribute of a user. That definition fits naturally on the User entity — a property of type UserRole (enum), with a private setter and no mutation method, participating in the domain's invariants automatically.

The Identity role system provides a different model — many-to-many, mutable, framework-owned — for a different purpose. Aligning the project's single-role business model to Identity's model requires structural adjustments (convention-based single-role enforcement, immutability guards, sync code) that add cost without adding capability. Using the business role directly avoids all of this.

The consequence for authorization is that every authorization check resolves the role through ICurrentUserService, which loads the business user once per request. The cost is one database lookup per request (cached per request), which is acceptable and which the alternative — a claims-based check — would replace with login-time staleness. The business role is checked against the current value, not a snapshot.

## Consequences

### Positive

- One source of truth for the user's role.

- The role is subject to the domain's own invariants (single value, immutable after creation) rather than requiring parallel enforcement.

- Authorization reads the *current* role, not a stale claim from login.

- Removing Identity roles eliminates a class of synchronization bugs and the code that would have managed them.

- The domain User.Role concept is expressible in tests without a UserManager.

### Negative

- Authorization checks require a database read of the business user, whereas claims-based checks are in-memory. Mitigation: ICurrentUserService caches the business user per request; the query is indexed; the load happens once per request regardless of how many authorization checks occur.

- New authorization policies must resolve role through ICurrentUserService, not through the standard \[Authorize(Roles = "...")\] attribute. Mitigation: policies are registered centrally in the composition root and consistently use the shared role-checking handler.

- Some [ASP.NET](https://asp.net/) Core Identity features assume Identity roles are populated (e.g., UserManager.GetUsersInRoleAsync). Mitigation: these features are not used by the project; the AspNetRoles and AspNetUserRoles tables remain empty.

## Revisit When

- The business model relaxes the single-role constraint (e.g., allows a user to hold multiple roles).

- The business model allows changing a user's role after account creation.

- A framework feature genuinely requires Identity roles to be populated and the feature's value justifies the synchronization cost.

- The per-request business-user load becomes a measured performance problem that caching cannot mitigate.

None are currently active.

## Open Questions

None.

**End of ADR-0005.**
