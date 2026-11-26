# ADR-0012: Guid User Identifiers Throughout the Application

**Status:** Accepted  
**Date:** 2026-11-12 (amended 2026-11-16)  
**Decision type:** Architecture  
**Scope:** The identifier type for a user, from the Identity store through the domain entity through every layer that references a user  
**Related:** ADR-0002, ADR-0003, ADR-0005, ADR-0006

**Decision drivers:**

- The identifier type must work with [ASP.NET](https://asp.net/) Core Identity's key abstraction, which supports IdentityUser\<TKey\> with a configurable key type.

- The identifier crosses every layer (Identity store, domain entity, application signatures, DTOs, claims); the choice propagates to all of them.

- The identifier is exposed in URLs and in claim values; predictability is a security posture concern, not just a technical convenience.

- The user table is small (dozens of users) and is not on a performance-critical path.

## Context

The user identifier crosses every layer of the application. It is:

- The primary key of the AspNetUsers table (via ApplicationUser).

- The primary key of the Users business table (via the User domain entity).

- A foreign key in ProjectMemberships, Projects.CreatedByUserId, Submittals.CreatedByUserId, Revisions.SubmittedByUserId, Reviews.ReviewerUserId, ReviewReassignments.PriorReviewerUserId (and others), StatusTransitions.ChangedByUserId, and every audit table.

- The value carried in the ClaimsPrincipal (from [ASP.NET](https://asp.net/) Core Identity's claim emission).

- A parameter on every Application service method that records an actor.

- A property on every DTO that identifies a user.

The choice of identifier type propagates to all of these. Changing it later means a schema migration and a change to every layer.

The question is: **which identifier type for User** — and does the choice interact with anything beyond a routine storage decision?

The interaction that makes this decision non-routine is [ASP.NET](https://asp.net/) Core Identity's key-type parameterization. IdentityUser\<TKey\> allows the key type to be chosen; the default IdentityUser uses string. Each alternative type has different characteristics for storage, generation, exposure, and cross-layer consistency.

This ADR decides the User identifier specifically. Other entities (Submittal, Project, Revision, etc.) also use Guid, following the same reasoning, but their choice does not interact with a framework's key-type expectation and is captured in the Data Model Document (v1.1, EX-06 and column definitions) rather than in a dedicated ADR.

## Decision

**The user identifier is** Guid **throughout the application.**

Five rules:

1.  **The Identity user type uses** Guid **as its key:** ApplicationUser : IdentityUser\<Guid\>. The AspNetUsers table's primary key is uniqueidentifier.

2.  **The business** User **entity uses** Guid **as its identity:** User.UserId : Guid, matching ApplicationUser.Id for the same user. The identifier is **generated at construction** by BaseEntity (Id = Guid.NewGuid()) and is **not passed into** User.Create(...). During user provisioning, the application service:

    - Creates the business User first via User.Create(email, displayName, role).

    - Reads the generated User.Id.

    - Supplies that value as ApplicationUser.Id before calling UserManager.CreateAsync(...).

The equality ApplicationUser.Id == User.UserId is preserved by the **provisioning flow**, not by parameter passing to the domain factory. Identity integration remains the only place that relies on this equality; every other layer sees Guid throughout.

3.  **Every user-identifier parameter, property, and foreign key uses** Guid**:** service method parameters (Guid userId, Guid reviewerUserId, Guid byUserId), domain entity properties (Review.ReviewerUserId : Guid), and database foreign keys (UNIQUEIDENTIFIER).

4.  **The string-to-**Guid **boundary exists only inside the** ICurrentUserService **implementation.** Claims are strings — ClaimsPrincipal carries the user ID as a string claim, per [ASP.NET](https://asp.net/) Core's design. The implementation of ICurrentUserService parses the claim's string value into a Guid and exposes it as Guid?. Application services, controllers, and domain entities only ever see Guid, never the string form.

5.  User.Create **does not accept an external identifier.** The factory signature is User.Create(string email, string displayName, UserRole role). This is a deliberate constraint:

    - Provisioning always creates the business user first, then the Identity user.

    - Backfilling a business User for an existing ApplicationUser.Id, or seeding test data with fixed user IDs, would require a new overload (e.g., User.Create(Guid id, ...) supported by a new protected BaseEntity(Guid id) constructor). That overload is **out of v1 scope** — no use case requires it.

    - If a use case requiring external IDs emerges (admin data recovery, migration, cross-environment import), it belongs to a future amendment to this ADR, not to the current factory surface.

The persistence schema and column types are specified in the Data Model Document; the implementation choices (e.g., NEWSEQUENTIALID() for default value generation) are specified in Infrastructure Design.

**Rejected variants:** int / IDENTITY (see Alternatives Considered); long / BIGINT (same reasoning as int, with larger storage); string (matches Identity's default but stores the Guid as text, larger and harder to distinguish from other string fields); ULID / Snowflake (sortable alternatives whose benefits apply to high-write tables, not the user table); sequential Guid generation via NEWSEQUENTIALID() combined with int business identifiers (a hybrid that would reintroduce the coupling problems of int while adding complexity — see Alternatives Considered).

## Alternatives Considered

### int / IDENTITY

Use a 32-bit auto-incrementing integer as the user key. Identity supports IdentityUser\<int\>; the schema would use INT IDENTITY for both AspNetUsers.Id and Users.UserId.

**Not chosen.** Three costs outweigh the storage savings:

- **Identity framework friction.** IdentityUser\<int\> is supported but non-default. When the default IdentityUser\<string\> (Guid) is overridden to IdentityUser\<int\>, the framework's automatic identity migrations need adjustment, and some scaffolding tooling assumes Guid. The friction is small but real, and it is paid on every identity-related integration point.

- **Predictable identifiers.** int identity values are trivially enumerable — /users/1, /users/2, /users/3. The information leakage is minor for internal applications (you can guess how many users exist) but is a security posture that requires effort to mitigate (opaque URLs, route constraints). Guid removes the concern structurally.

- **Cross-environment portability.** Development, staging, and production environments each generate their own int sequence starting from 1. Moving data between environments requires either a re-keying step or coordination of identity ranges — a real operational task, not a hypothetical one. Guid values are globally unique; the same row can be imported into any environment without collision.

The one advantage int provides — smaller storage and sequential clustered-index inserts on the user table — is negligible at this project's user count (dozens of users). It is a genuine advantage for high-volume tables (millions of rows), not for the user table.

### long / BIGINT

Same reasoning as int, with larger storage and a later overflow horizon (which the application will never reach).

**Not chosen.** No advantage over int at this project's scale, and all of int's costs.

### string (Identity's Default)

The default IdentityUser uses string as its key. Choose this by using IdentityUser directly (or IdentityUser\<string\>).

**Not chosen.** The default is a Guid rendered as text — not a different identifier strategy, just a different storage representation of the same value. Choosing string means:

- **Larger storage.** A Guid string is 36 characters; the Identity framework's default column length for keys is NVARCHAR(450) (shared with other indexed string columns). A native uniqueidentifier is 16 bytes. The user table's PK is small; the difference is minor. But the same choice propagates to every foreign key column — ReviewedByUserId : NVARCHAR(450) across a dozen tables — where the aggregate cost becomes meaningful.

- **String comparisons everywhere.** Guid comparison is a 16-byte binary comparison; string comparison is a character-by-character comparison, typically with a collation. Negligible for user-scale operations, but the wrong default to establish.

- **Confusion with other strings.** User.UserId : string would sit alongside User.Email : string, User.DisplayName : string. The type system would no longer distinguish "user identifier" from "arbitrary text field." Guid provides a distinct type that the compiler enforces.

string is defensible when the project needs to accommodate a polymorphic identity (e.g., external identities with non-Guid keys). This project uses [ASP.NET](https://asp.net/) Core Identity as the sole provider (ADR-0006), which emits Guid keys. The type should match the actual value.

### ULID / Snowflake / KSUID

Alternative globally-unique identifier formats designed to be sortable. ULIDs are GUID-shaped (128-bit) but lexicographically sortable; Snowflakes are 64-bit with embedded timestamps and machine identifiers.

**Not chosen.** These formats are the right choice for high-write entities where sequential insertion matters for clustered-index efficiency, or for distributed systems where timestamp ordering is meaningful. Neither applies to the user table:

- **The user table is not high-write.** Users are created at provisioning time (dozens, over months). Sequential insertion efficiency is irrelevant.

- **The user table is not distributed.** Single-tenant, single-instance deployment (ADR-0009); one database. There is no coordination problem to solve.

- **Identity framework expects** IdentityUser\<TKey\> **with a well-known key type.** ULID/Snowflake support would require IdentityUser\<string\> (rendered ULID/Snowflake) or a custom key type — additional integration work with no benefit at this scale.

Choosing ULID/Snowflake for the User ID would be choosing a high-write entity strategy for a low-write table.

### int Business Identifier with Guid Identity Key (Hybrid)

Keep AspNetUsers.Id as Guid (matching Identity's default flow) but expose a Users.UserNumber : int for URLs and internal references. Two identifiers per user.

**Not chosen.** The hybrid introduces two identifiers where one suffices — every reference can be to either, and the boundary must be enforced consistently. The UserNumber would face the same enumerable-ID leakage concern as int, with the additional cost of maintaining two identifiers in sync. The Guid alone serves all purposes: the primary key, the URL value, and the claim value.

### Guid with NEWID() Default (Not NEWSEQUENTIALID())

Choose Guid but use NEWID() (random Guid) as the SQL Server default, rather than NEWSEQUENTIALID().

**Not chosen.** The default used is NEWSEQUENTIALID() (per Infrastructure Design). NEWID() generates random Guids; each insert into the AspNetUsers clustered index lands at a random page, causing page splits and fragmentation. NEWSEQUENTIALID() generates Guids that are greater than the previous one, so inserts append to the end of the index — sequential access patterns, no random page splits. The difference is negligible at user-table scale but is the correct default to establish for a schema that will grow. This is mentioned here because the choice between NEWID and NEWSEQUENTIALID is a nuance within the "Guid" decision, not a different decision.

## Rationale

Guid is the correct identifier type for this project because:

- **It is the natural type for [ASP.NET](https://asp.net/) Core Identity.** IdentityUser\<Guid\> uses the framework's expected key type. No custom integration, no scaffolding adjustments, no assumptions violated.

- **It is what the Domain's** User.UserId **already needs.** ADR-0002 (unified model) means one User class is both the domain entity and the persistence entity. That class has an identity property. Guid is the type that works with Identity, with EF Core, and with the domain's identity-equality semantics.

- **It is what the Application layer's contracts already expect.** Per ADR-0003, service methods take Guid userId parameters. Per Application Design §2.6, ICurrentUserService returns Guid?. The Guid choice is consistent across every layer.

- **It avoids the classic alternatives' costs.** int requires framework friction, predictable URLs, and cross-environment coordination. string stores the same Guid value less efficiently and provides a weaker type distinction. long has int's drawbacks without a benefit. ULID/Snowflake solve problems the user table does not have.

The scope of the decision — user identifiers specifically — is narrow but real. It is the point at which the framework's key-type expectation (Identity), the domain model's identity (User entity), and the application's contract surface (service signatures) all intersect. Other entities also use Guid, but their choice does not raise these specific questions and is captured in the Data Model Document.

**Identifier generation and propagation.** Rule 2 was amended to make explicit that the User identifier is generated at construction by the base entity, not passed into the domain factory. This aligns with the broader domain design principle: identity is part of the entity's own creation, not something an external caller supplies. The provisioning flow is the only place where the User.Id is read back and used to construct the ApplicationUser, ensuring the 1:1 linkage without requiring the domain factory to accept a caller-supplied identifier. This keeps User.Create focused on *creating a user*, not on *binding to an existing identity record* — the latter is a provisioning concern, handled by the Application and Infrastructure layers where it belongs.

## Consequences

### Positive

- **Identity integration works with the framework's expected types.** No custom IdentityUser\<TKey\> derivation, no custom user store, no scaffolding adjustments.

- **One** Guid **from every layer.** ApplicationUser.Id == User.UserId == the parameter of every service method == the FK in every referencing table. No conversion code between layers, except the single string-to-Guid parse in ICurrentUserService.

- **Non-guessable identifiers.** URLs, DTOs, and claims carry opaque values. Enumerating users is not trivial.

- **Cross-environment portability.** The same row can be moved between dev, staging, and production without re-keying. Database seeding and data import are straightforward.

- **Distinct type in the domain.** Guid UserId cannot be confused with string Email or int ProjectCount. The compiler prevents accidental misuse.

- **Matches the rest of the schema.** Every other entity uses Guid (per Data Model v1.1). The User table follows the same pattern; there is no "special" entity that uses a different ID type.

- **Domain factory has a minimal surface.** User.Create takes only business data (email, display name, role). It does not accept an identifier the caller must generate and pass in — the factory owns identity, which is consistent with the entity lifecycle rules in Domain Design (EC-03, ID-04).

### Negative

- **Larger storage than** int**.** A uniqueidentifier is 16 bytes vs. 4 bytes for int. At user scale (dozens of rows) and in foreign key references (a dozen tables, dozens to hundreds of rows each), the aggregate difference is measured in kilobytes. Not a concern.

- **Non-sequential identifiers in URLs and logs.** Comparing GUIDs is harder for humans than comparing integers, and URLs like /users/7e9c8a4b-3f1d-4a2e-8b5c-1d2e3f4a5b6c are less readable than /users/42. Mitigation: users are identified by display name and email in the UI, not by ID; the ID appears in URLs but is not meant to be a human-facing label.

- **Clustered-index insert pattern is less efficient than** int IDENTITY**.** Random Guids cause page splits; sequential Guids do not. Mitigation: NEWSEQUENTIALID() is used for default generation (Infrastructure Design). At the user table's insertion rate (dozens over months), the difference is unmeasurable.

- **The claim is a string, not a** Guid**.** ClaimsPrincipal.FindFirst(ClaimTypes.NameIdentifier).Value is a string representation of the Guid. Every layer that reads the claim must parse it. Mitigation: only ICurrentUserService reads the claim; its implementation parses to Guid? once per request; every layer above it uses Guid.

- **Testing requires non-trivial** Guid **values.** A test cannot assume a UserId == 1 or UserId == 2. Tests that need predictable identities must construct fixed Guids (e.g., Guid.Parse("...")) or use helper methods. Mitigation: this is a standard pattern; the fixed-Guid approach is well-established in test suites.

- **Provisioning ordering is load-bearing.** Because User.Create generates its own Id, the provisioning flow must create the business User before the ApplicationUser, then read back User.Id to supply to Identity. The reverse order (Identity user first) would require a caller-supplied identifier, which User.Create does not accept. Mitigation: the provisioning implementation (IUserProvisioningService) encapsulates this ordering in a single atomic operation (per Security Design §4.4 and Application Design §2.7); no caller sees or depends on the order. Documented in the implementation's XML doc comment and in Security Design §4.4.

- **No external-ID overload in the factory surface.** Backfilling a business User for an existing ApplicationUser, seeding test data with fixed IDs, or importing users from another environment would require a new factory overload. Mitigation: none of these use cases is in v1 scope; if one arises, adding User.Create(Guid id, ...) (backed by a new protected BaseEntity(Guid id) constructor) is a straightforward extension that does not touch any existing code path. The current factory surface remains minimal and correct for v1.

## Revisit When

- **A regulatory or interoperability requirement forces numeric identifiers.** Certain healthcare, financial, or government systems require integer identifiers in data exchanges. If such a requirement appears, the trade-off becomes a business decision.

- **The user table grows to high volume.** The project would need to reach tens of thousands of users before the storage or index-pattern differences between Guid and int become measurable. At that scale, this decision would be worth re-evaluating.

- **The Identity framework's key type expectation changes** (e.g., a future version defaults to a different type or makes Guid non-default) — the friction argument would need re-evaluation.

- **A second identity provider with a different key type is introduced.** ADR-0006 defers external identity provider support. If SSO via a provider with non-Guid keys is adopted, the User.UserId might need to accommodate external provider keys — a decision that would touch this ADR.

- **A structural issue emerges from the choice.** For example, if claims parsing turns out to be expensive per request, if serialization of Guid DTOs is problematic in a client integration, or if a specific database provider requires a different type for optimal performance.

- **A use case emerges that requires caller-supplied user identifiers.** Data backfill, admin recovery, cross-environment import, or test seeding with fixed IDs would justify adding the User.Create(Guid id, ...) overload and a protected BaseEntity(Guid id) constructor. That extension is compatible with the current decision; it simply adds a factory path for cases where the identifier is externally known.

None are currently active.

## Open Questions

None.

*End of ADR-0012.*
