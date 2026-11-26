# ADR-0009: Single-Tenant Deployment per Organization

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Whether one deployment serves one customer organization or many, and how tenancy affects the data model, authentication, and operations  
**Related:** ADR-0005, ADR-0006, ADR-0010

**Decision drivers:**

- The business model defines the tenant as the organization operating the deployment; external parties (subcontractors, suppliers, architects, engineers, owners) are data records, not users.

- The v1 product is an internal tool for a single organization, not a SaaS offering.

- Data isolation between customers is physical, not logical.

- Operational simplicity is a first-order concern at this scale; a multi-tenant schema and routing layer add complexity that has no consumer in v1.

## Context

Web applications with multiple customers can be deployed in several ways:

- **Single-tenant deployment** — one installation per customer. Each customer gets their own application instance and their own database.

- **Multi-tenant SaaS, shared database** — one application instance serves all customers; rows carry a TenantId and every query filters by tenant.

- **Multi-tenant SaaS, schema-per-tenant** — one application instance, one database per customer within a shared server, isolated by schema.

- **Multi-tenant SaaS, database-per-tenant** — one application instance, a separate database per customer, routed by tenant identifier at connection time.

The question this ADR answers is: **which model does the Submittal Tracker use in v1, and what are the constraints it imposes?**

The business model (v1.9 §11.3) establishes that "the application is operated by a single tenant organization's own staff." External participants — subcontractors, suppliers, architects, engineers — are data records, not users. There is no product plan for offering the application to other organizations in v1. This ADR formalizes the deployment implication of that business decision.

## Decision

**The Submittal Tracker is deployed as a single-tenant application: one deployment per customer organization, one database per customer, no tenant identifier in the schema or the application.**

Four rules:

1.  **One deployment serves one organization.** Each customer that adopts the application receives a separate deployment — their own application instance, their own database, their own storage root.

2.  **No** TenantId **column exists on any table.** The database is the tenant boundary. Every row in every table belongs to the single organization operating the deployment.

3.  **No tenant filtering logic exists in the application.** Queries do not filter by tenant because there is no other tenant to filter out. Cross-tenant leakage is impossible by construction, not by careful coding.

4.  **Configuration is per-deployment.** Connection strings, storage roots, secret values, and any customer-specific settings are supplied through each deployment's configuration. There is no shared configuration across customers.

Deployments are managed independently: backup, restore, upgrade, and scaling are per-customer operations, not per-application-wide operations.

**Rejected variants:** multi-tenant SaaS with shared schema (TenantId column on every table — see Alternatives Considered); schema-per-tenant (schema routing layer required, but only one tenant exists to route between); database-per-tenant (routing by tenant at connection time — same reasoning); logical partitioning within a shared deployment (every query would need a tenant filter, and every developer would need to remember to add it).

## Alternatives Considered

**Multi-tenant SaaS, Shared Database (TenantId on Every Table)**

One application deployment serves all customers. Every table has a TenantId column; every query filters by the current tenant; every insert sets the tenant.

**Not chosen.** This is the strongest alternative and the one most commonly presented as the "modern" default. It is not the right default for this project, for four reasons:

- **The business model is single-tenant.** The application is designed for one organization's internal staff. External parties are data records, not users. There is no multi-organization offering to support — the schema, the authentication, and the authorization model are all shaped around a single tenant.

- **Tenant filtering is invisible and fragile.** With a TenantId on every table, every query must filter by tenant. This is a per-query responsibility that must be enforced everywhere — either by a framework feature (EF Core global query filters) or by careful discipline (adding .Where(x =\> x.TenantId == tenantId) to every query). A single forgotten filter becomes a data leak between customers. For a single-tenant application, that risk simply does not exist.

- **Cross-tenant indexes and constraints.** Unique constraints, indexes, and foreign keys all need to be tenant-scoped (UNIQUE (TenantId, Number) on Projects, etc.). This adds complexity to the schema that has no consumer in v1.

- **Authentication and authorization complexity.** Users authenticate against a tenant-aware identity store; authorization checks both role and tenant; cross-tenant user access is explicitly excluded. Each of these would need dedicated design that is not required in a single-tenant model.

The multi-tenant model is the correct choice when a SaaS product is the goal — many customers, self-service onboarding, shared infrastructure. This project is not that product. Adding multi-tenancy to serve a hypothetical future SaaS need would be speculative architecture, which the project's principles explicitly avoid.

**Multi-tenant SaaS, Schema-per-Tenant**

One application deployment, one database server, separate schemas (tenant_a.submittals, tenant_b.submittals) per customer. Isolation at the schema level; routing at connection time.

**Not chosen.** This variant sits between shared-schema multi-tenancy and database-per-tenant. It provides better physical isolation than a shared schema (a customer's data cannot be accidentally joined with another's without a cross-schema query, which is unusual). But it requires:

- A schema-provisioning process for each new customer.

- A routing layer that resolves "which schema for this request" — typically by tenant identifier on the URL, in the user's claims, or in a connection string parameter.

- Migration tooling that applies the same migration to every schema in lockstep.

At one customer, none of this has a consumer. At many customers, it becomes a real solution — but reaching "many customers" is a business decision, not an architectural one.

**Multi-tenant SaaS, Database-per-Tenant**

One application deployment, separate databases per customer. Routing by tenant identifier at connection time.

**Not chosen.** Same reasoning as schema-per-tenant, with an additional dimension: each database has independent backup, restore, and migration state, which is operationally complex to manage consistently. Database-per-tenant is the right choice for a SaaS product with strong isolation requirements (e.g., regulated industries), but that product is not v1 of this application.

**Logical Partitioning Within a Shared Deployment (No Formal Multi-Tenancy)**

One deployment, one database, but rows are partitioned by some other criterion (e.g., OrganizationId) that functions as a de facto tenant identifier.

**Not chosen.** This is multi-tenant SaaS by another name, without the discipline of a multi-tenancy pattern. Every query would need to filter by OrganizationId, but the codebase and the schema would not declare that this is what is happening. The failure mode is identical to shared-schema multi-tenancy — a forgotten filter leaks data across organizations — but with less clarity about the invariant. If multi-tenancy is the goal, adopt it explicitly (see above). If it is not the goal, do not introduce an organization dimension for which no organization exists.

## Rationale

The choice follows from the business model, not from a technical preference. The application is designed to serve one organization's internal staff. External parties are data records. There is one tenant. The deployment model reflects this: one deployment, one database, no TenantId.

The consequences of this choice are largely positive and mostly permanent:

- Every query in the codebase is simpler because there is no tenant filter to add.

- Every schema change is simpler because there is no tenant-scoping to consider.

- Authentication and authorization do not have a tenant dimension.

- Operational complexity scales linearly with customers, but linearly with customers is fine when there are few customers and the plan is not to become a SaaS product.

The trade-offs are real and worth naming precisely:

- **Operational cost scales with customers.** Each new customer requires provisioning, upgrades, monitoring, and backup — the same work as the first, without economies of scale. For one customer (the current deployment), this is the correct amount of work. For ten customers, it would be significant. For a hundred customers, it would be prohibitive.

- **No centralized cross-customer analytics.** With separate databases, there is no single query that can answer "which products are being submitted across all our customers?" This is not a current requirement; the deployment's business value is per-customer.

- **Upgrade coordination.** Deploying a new version of the application requires upgrading every customer's deployment independently. There is no "ship it once" story.

- **No self-service onboarding.** Each customer must be provisioned by an operator. There is no sign-up flow, no automated provisioning, no self-service.

Each of these trade-offs is acceptable for the current scope. Each becomes a trigger for revisiting this decision (see Revisit When).

## Consequences

### Positive

- The data model has no TenantId columns; every table is tenant-scoped by definition.

- No tenant-filtering code exists in the application, so cross-tenant leakage is impossible by construction.

- Unique constraints, indexes, and foreign keys are simpler — no composite tenant-scoped keys.

- Authentication and authorization have no tenant dimension.

- Each customer's data is physically isolated; a failure in one customer's deployment does not affect another's.

- Each customer can be configured independently — backups, retention, deployment cadence — without shared-infrastructure constraints.

- Customers with strong data-isolation requirements (regulatory, contractual) are satisfied by physical separation.

- The application has no "which tenant?" branching logic in any layer.

### Negative

- Operational cost scales linearly with the number of customers. Mitigation: the current deployment serves one customer; the cost model is acceptable at this scale. Multi-tenancy becomes worth evaluating when the number of customers justifies the operational burden.

- Upgrading to a new application version requires deploying to each customer independently. Mitigation: in a single-customer deployment, this is a single deployment. If customer count grows, deployment automation becomes a requirement.

- Cross-customer analytics are impossible from the deployment's databases. Mitigation: not a current requirement. If it becomes one, a separate data warehouse or aggregate reporting system would be built alongside the deployments (not from them).

- Customers with strong isolation requirements must be told that the deployment is theirs alone; they cannot be consolidated onto a shared environment without breaking the isolation guarantee. Mitigation: this is a feature, not a cost.

- The team must operate N deployments rather than one. Mitigation: operational procedures (backup, upgrade, monitoring) are documented once and applied per deployment.

## Revisit When

- **A multi-tenant SaaS offering is planned.** If the organization intends to sell the application to multiple customers with self-service onboarding, shared infrastructure, and centralized billing, single-tenant becomes the wrong deployment model.

- **Customer count grows to the point where per-customer operational cost becomes prohibitive.** The threshold is not fixed; a rule of thumb is when deployment, upgrade, or backup operations consume more than a small fraction of the team's time.

- **Cross-customer analytics becomes a first-class requirement** — e.g., "which materials are being specified across our customer base?" A shared data warehouse can address this without changing the deployment model, but if the requirement extends to real-time cross-customer queries, multi-tenancy becomes worth evaluating.

- **A regulatory or contractual requirement forces physical separation for one customer** — this is the opposite direction; it reinforces the single-tenant decision rather than undermining it. If such a requirement affects only some customers, a hybrid (single-tenant for regulated, multi-tenant for others) becomes the design question.

- **A customer demands self-service provisioning or self-managed deployment.** If customers must be able to spin up their own deployment from a portal, the deployment model shifts toward a managed multi-tenant platform.

- **The team acquires multi-tenancy expertise and infrastructure** (tenant-aware routing, provisioning, monitoring) that reduces the cost of the multi-tenant path. The trade-off shifts only when the cost of the multi-tenant model is reduced, not when the benefit of single-tenancy is reduced.

None are currently active.

## Open Questions

None.

**End of ADR-0009.**
