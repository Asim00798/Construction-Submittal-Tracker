# ADR-0016: Audit-Payload Associations Modeled as Domain Entities

**Status:** Accepted  
**Date:** 2026-11-16  
**Decision type:** Architecture  
**Scope:** How an association between two entities is modeled when it carries business-meaningful audit payload  
**Related:** ADR-0001, ADR-0002, ADR-0003, ADR-0011, ADR-0013, ADR-0014

**Decision drivers:**

- Audit trail consistency across the domain: ADR-0011 establishes that audit context (who, when, why) is captured inside domain methods and persisted atomically with the fact it records.

- ADR-0002's unified model means domain entities are also persistence entities — there is no separate persistence layer to hide audit columns from the domain.

- ADR-0013's module boundaries mean the cross-module side of an association has no navigation property to the other side, so an implicit EF many-to-many cannot be expressed at all for cross-module associations.

- ADR-0014's cross-module foreign keys allow the relationship but do not force the modeling choice.

- The Data Model declares audit columns (AddedByUserId, SelectedByUserId, and their timestamps) on the two association tables. That is a data-model fact, not a modeling preference.

## Context

The Submittal Tracker schema contains two association tables in v1:

- ProjectMemberships — records which users belong to which projects. Composite PK (ProjectId, UserId). Payload: AddedAt, AddedByUserId.

- ProjectSpecSections — records which spec sections a project has selected. Composite PK (ProjectId, SpecSectionId). Payload: SelectedAt, SelectedByUserId.

Both are many-to-many relationships at the database level (one project has many members; one user can be a member of many projects). Both carry **audit payload** — the timestamp and the acting user who authorized the association. Both are declared in the Data Model with those columns, and both are declared in the Domain Model (E2, E3) as entities owned by Project.

Two forces push against the "just a join table" reading:

1.  **The audit payload is business data, not schema plumbing.** "Which project manager added this user, and when?" is a question with business meaning — for handover, for audit, for dispute resolution. It is the same class of question the domain treats as first-class on StatusTransition, ReturnByOverride, and ReviewReassignment (per ADR-0011).

2.  **EF Core's implicit many-to-many cannot express payload.** HasMany().WithMany() produces a join table with only the two FK columns. To add AddedByUserId and AddedAt, the association must be promoted to an **explicit join entity** — but that is a persistence mechanism decision, not a domain modeling decision, and the domain still needs to decide whether to expose that entity, hide it behind shadow properties, or represent it as a pure domain concept.

The question this ADR answers: **when an association carries business-meaningful audit payload, is it modeled as a domain entity, or as a pure join with the payload buried in infrastructure?**

This ADR does not decide whether associations should *have* audit payload — the Data Model already does. It decides how to model the ones that do. It also does not decide FK enforcement (ADR-0014) or cross-module reference rules (ADR-0013); it only decides the shape of the entity that the association becomes.

## Decision

**An association between two entities that carries business-meaningful audit payload — recording who authorized the association and when — is modeled as a domain entity owned by the module that governs the association.** It is not modeled as a pure join table, an EF implicit many-to-many, or an entity hidden behind shadow properties.

Seven rules:

1.  **Association entities are domain entities.** They live in the Domain layer, in the owning module's namespace, alongside the entity that owns them (ProjectMembership and ProjectSpecSection live in Domain.Projects.Models, alongside Project).

2.  **The audit payload is expressed as the entity's own properties** (AddedByUserId, AddedAt, SelectedByUserId, SelectedAt) — not borrowed from BaseEntity.CreatedByUserId/CreatedAt. The property names carry the business meaning ("who added this member" is different from "who created this row"), and mapping BaseEntity fields to differently-named columns would obscure that intent.

3.  **Association entities do not inherit** BaseEntity**.** They have a composite primary key (the two FKs), no surrogate Id, no RowVersion, and no separate CreatedAt/CreatedByUserId. They are insert-only and delete-only; they are never updated. Per Data Model §3.4 and EX-06, insert-only entities do not carry a concurrency token.

4.  **Association entities are owned by one side of the association.** Project owns ProjectMembership and ProjectSpecSection collections. The owning entity exposes named methods (AddMember(userId, byUserId, at), SelectSpecSection(specSectionId, byUserId, at), RemoveMember(userId), DeselectSpecSection(specSectionId)). The association entity itself has no public constructor; it is created inside the owning entity's method.

5.  **The cross-module side of the association has no back-reference.** User does not have a Projects collection; SpecSection does not have a Projects collection. Per ADR-0013's module dependency rules, Users cannot depend on Projects, and SpecSections depends on Users and Common only. The association exists in one direction, enforced by module boundaries.

6.  **The acting user and timestamp are passed as method parameters.** Project.AddMember(userId, byUserId, at) — not AddMember(userId) with an injected clock or current-user service. Per ADR-0011 and ADR-0001's framework-independence rule, the Application layer supplies these values from ICurrentUserService and TimeProvider, and the domain method captures them into the association entity.

7.  **The rule is general, not specific to the two current entities.** Any future association that carries business-meaningful audit payload is modeled as a domain entity under the same rules. An association *without* audit payload may be modeled as EF implicit many-to-many, an explicit entity, or a plain collection — the choice is open and should be made case by case.

**Explicit applications in v1:**

- ProjectMembership — entity, owned by Project, payload AddedByUserId/AddedAt.

- ProjectSpecSection — entity, owned by Project, payload SelectedByUserId/SelectedAt.

## Alternatives Considered

**EF Core Implicit Many-to-Many with Interceptor-Populated Audit Fields**

Configure Project ⟷ User and Project ⟷ SpecSection as implicit EF many-to-many. Use an EF SaveChanges interceptor to populate AddedByUserId and AddedAt on insert.

**Not chosen.** Three problems:

- **The interceptor cannot express business intent.** It can populate "who added this row" from ICurrentUserService — but it cannot distinguish *why* the row exists. An interceptor sets AddedByUserId for every insert into ProjectMemberships; the domain cannot say "this PM authorized this membership." The intent (business) and the mechanism (technical) get conflated.

- **The domain method loses the actor parameter.** Project.AddMember(userId) — with no byUserId — would rely on the interceptor to silently set the actor. The application layer's call site would no longer carry the authorization context in its signature. Per ADR-0011, that is a structural loss: the domain method that performs the state change should record the actor who authorized it.

- **The interceptor cannot populate the corresponding domain audit if one is ever needed.** If the business later demands an audit trail of *every* membership change (added by X, removed by Y), a pure join cannot support it. The current design leaves that door open at zero cost.

**Implicit Many-to-Many, Drop the Audit Payload**

Configure implicit many-to-many. Amend Data Model §3.2 to remove AddedAt/AddedByUserId and SelectedAt/SelectedByUserId. The association becomes a pure (ProjectId, UserId) or (ProjectId, SpecSectionId) tuple.

**Not chosen.** The audit payload is business-meaningful, not decorative:

- **"Who added this member to this project?"** is the same class of question answered for every other state-changing operation in the domain. Dropping it here would be inconsistent with StatusTransition, ReturnByOverride, ReviewReassignment.

- **The Data Model already declares these columns** and the Domain Model already classifies both associations as entities (E2, E3). Removing the payload would require coordinated amendments across Data Model, Domain Model, and Infrastructure Design — a large change to save fifteen lines of entity code.

- **For a domain with an audit-heavy design** — a submittal tracker whose entire value proposition includes traceability — dropping audit fields on one of the two association tables is a coherence problem, not a simplification.

If the business later decides membership is a *low-stakes configuration operation* (a legitimate future decision — some tenants may not care who added whom), this alternative becomes viable and the ADR should be revisited. The Revisit When section names this trigger.

**Shadow Properties on a Pure Join**

Keep the association as a pure domain join (no ProjectMembership entity), but configure AddedByUserId/AddedAt as **EF shadow properties** on the join table. Domain sees only (ProjectId, UserId); the audit columns are populated by the interceptor and read by query projections.

**Not chosen.** Two problems:

- **The domain loses the ability to expose membership history.** If a future query needs "who added this user?" — an audit question, a handover question, a dispute-resolution question — the shadow property cannot be exposed through a domain entity, only through a query projection. Every consumer must go through a query contract; the domain model has no way to represent the fact.

- **The application service loses the explicit parameter.** Project.AddMember(userId, byUserId, at) becomes Project.AddMember(userId), with the actor buried in an interceptor. This is the same objection as the first alternative, at a smaller scale. The interceptor's silent population of audit fields is acceptable for CreatedAt/CreatedByUserId on entities whose *purpose* is not audit (a Project's creation timestamp is incidental), but not for entities whose *purpose includes* the audit fact (a membership's existence is defined in part by who authorized it).

**Own the Audit as a Separate Audit-Record Entity (like StatusTransition)**

Model ProjectMembership as a pure join, and add a MembershipAdded audit record entity that captures ProjectId, UserId, AddedByUserId, AddedAt. The join and the audit are two tables. Model ProjectSpecSection similarly with SpecSectionSelected.

**Not chosen.** This is the most interesting alternative — it aligns with ADR-0011's "audit records created inside domain methods" pattern. It is rejected for a specific reason:

- **Membership has no state transitions.** ADR-0011's audit pattern applies to entities that *transition between states* (Submittal, Review, Revision). The audit record captures the *transition* — the from-state, the to-state, the actor, the timestamp. For a membership, there is no state: the membership either exists (someone is a member) or doesn't. The "who added it" is not a record of a transition — it is a defining property of the fact itself. ADR-0011 explicitly names this distinction in its rationale: *"business audit records capture the meaning of a state change."* Membership has no state change to capture.

- **Two tables for one fact.** A MembershipAdded audit record on top of a ProjectMembership join means every membership is persisted twice — once as the current fact (the join row) and once as the audit record. For a membership, the current fact *is* the fact, and it always carries the same payload. The audit and the current state would be permanently redundant.

- **Removal has no companion audit.** Removing a member would either need a MembershipRemoved audit record (making the schema four tables for one logical thing) or the removal would have no audit trail at all (which loses more than keeping the payload on the entity would have saved).

- **ADR-0011 explicitly considered this shape** in its *"Separate Audit Service"* alternative and rejected it for StatusTransition-class audit records. The same reasoning applies here, at a smaller scale.

The narrower rule this ADR records — *"audit on facts, not transitions, lives on the fact"* — is a useful complement to ADR-0011's *"audit on transitions lives inside the transition method."*

## Rationale

Four judgments underpin the decision:

1.  **The audit payload is part of the fact, not decoration on it.** A ProjectMembership is not just "user X is in project Y." It is "user X was added to project Y by PM Z on date D." Those are the same fact. Separating the payload into a shadow property or a parallel audit record would split an atomic business fact into two representations.

2.  **ADR-0011's audit pattern extends naturally here.** ADR-0011 says audit context is created inside the domain method that produces the fact. For state transitions, "the fact" is a state change; for associations, "the fact" is the association's creation. The same rule — the domain method that knows the fact should record it, with actor and timestamp as parameters — applies uniformly. The current decision is a consequence of ADR-0011, not a departure from it.

3.  **ADR-0013's module boundaries force the point.** A cross-module association cannot be modeled as EF implicit many-to-many, because the cross-module side (User, SpecSection) has no navigation property back to the owning module. The question is therefore not "implicit M:N or explicit entity?" — it's "explicit entity with domain semantics, or explicit entity hidden behind infrastructure?" The decision is between the two flavors of explicit entity, and the audit payload tips the answer toward "domain entity."

4.  **The cost is small and the consistency is high.** ProjectMembership and ProjectSpecSection are fifteen lines of code each. Their EF configurations are minimal (HasKey(composite), no concurrency token, no separate audit mapping). The application service method signatures gain one parameter each (byUserId), matching every other domain method in the codebase. The total cost of the choice is negligible against the benefit of uniform audit semantics.

The cost that is *named honestly*: two entities exist that a "pure join" model would not require. Every new developer encountering ProjectMembership will ask "why isn't this a join table?" This ADR is the answer. If the ADR did not exist, the answer would be "because we decided once" — and the next developer would reasonably propose simplifying, silently dropping audit data.

## Consequences

### Positive

- **Audit trail is uniform across all domain facts.** Every state-changing operation in the domain — including associations — records who authorized it and when, using the same parameter-passing convention (ADR-0011 + ADR-0001).

- **Domain method signatures carry business intent.** Project.AddMember(userId, byUserId, at) states the authorization context at the call site. The application service cannot silently omit it; the compiler enforces the parameter.

- **The pattern is extensible.** Any future association with audit payload follows the same rule. The ADR's scope is general; only its applications are specific.

- **No interceptor reverse-engineering.** Audit values are recorded by the code that produces the fact, not inferred from change tracking. The code is transparent to a reader.

- **Consistent with the module dependency matrix.** The owning module (Projects) can express its own association entity; the cross-module side does not need to know about the relationship.

### Negative

- **Two entities exist that a "pure join" model would not require.** ProjectMembership and ProjectSpecSection are legitimate domain entities with their own files, their own EF configurations, and their own role in the entity graph. This is real complexity compared to HasMany().WithMany(). It is accepted as the cost of audit consistency.

- **EF implicit many-to-many cannot be used.** The Infrastructure configuration must explicitly map both entities as owned collections of Project, with HasKey over the composite, and the FK declarations. This is more code than EF's implicit join. It is also more explicit — the schema is legible in the configuration files rather than buried in EF's inferred shape.

- **Composite PK pattern diverges from the rest of the codebase.** All other entities use Guid Id. ProjectMembership and ProjectSpecSection use composite keys and do not inherit BaseEntity. A reader scanning the codebase for "how entities are shaped" will encounter two exceptions. The exceptions are justified (Data Model §3.4), but they are exceptions.

- AddedByUserId**/**SelectedByUserId **map to columns that** BaseEntity.CreatedByUserId **would otherwise map to.** Infrastructure Design must not apply the standard interceptor to these entities (or must configure the interceptor to skip them). This is a small configuration nuance to document.

- **A future "membership is low-stakes" decision would require reversing this ADR.** If the business ever decides that who-added-whom doesn't matter, this ADR becomes obsolete and both entities are simplified to pure joins. That is a legitimate future decision — the Revisit When section names it — but it is a reversal, not an extension.

## Revisit When

- **The business decides membership is a low-stakes configuration operation.** If the tenant's actual operation treats "who added which user to which project" as operational noise rather than audit-relevant data, the payload can be dropped, the Data Model amended, and both entities simplified to pure joins (EF implicit many-to-many becomes usable). This is a business decision, not a technical one — trigger it when the ADR's audit value no longer matches the tenant's reality.

- **A new association emerges that carries no audit payload.** The rule allows any future association *without* audit payload to be modeled as EF implicit many-to-many. If such an association is the majority of future cases, the current two entities become the exception rather than the pattern — worth reconsidering whether the general rule was the right generalization.

- **A regulatory or contractual requirement imposes a specific audit-trail format** (e.g., immutable append-only for membership changes, cryptographically signed). If so, a dedicated audit-record entity (the fourth alternative) becomes a live option, and the trade-off between "audit on the fact" and "audit as a separate record" needs re-evaluation.

- **Module consolidation merges** Projects **and** Users into one module, removing the cross-module constraint that currently forces the association to be one-directional. If that happens, EF implicit many-to-many becomes expressible at the domain level, and the objection shifts from "structurally necessary" to "audit-payload-driven." Worth revisiting whether the audit payload alone justifies the entity.

- **The association entities acquire state transitions.** ProjectMembership has no lifecycle today — added, then removed. If a future requirement adds a state (e.g., "pending approval," "suspended," "transferred"), the entity would gain the state-transition semantics that ADR-0011's audit pattern already handles, and the entity would become an even clearer fit. No action needed at that point — this ADR would simply apply more strongly.

None are currently active.

## Open Questions

None.

*End of ADR-0016.*
