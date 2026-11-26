# ADR-0010: No External Business Integrations in v1

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** Which external business systems the application communicates with, and how the application's external surface is bounded  
**Related:** ADR-0006, ADR-0007, ADR-0008, ADR-0009

**Decision drivers:**

- The v1 scope is an internal tool for one organization's staff; no external systems need to be reached to deliver its business value.

- Every external integration adds credential management, failure modes, version-tracking, and integration-testing surface.

- A self-contained application has a smaller operational and security footprint than one that reaches into external systems.

- Business integrations should be driven by concrete, demonstrated requirements, not anticipation.

## Context

Construction-management applications commonly integrate with adjacent business systems:

- **Project management and construction platforms** — Procore, Autodesk Construction Cloud, Bluebeam, Primavera. These often hold the project record, drawings, RFIs, and change orders alongside submittals.

- **Document management systems** — Box, SharePoint, Google Drive, specialized construction document controllers.

- **Email delivery services** — SMTP servers, SendGrid, Mailgun, SES. Used for outbound notifications, password reset, digests.

- **Payment services** — for SaaS billing (not applicable to this single-tenant deployment).

- **External identity providers** — Azure Entra ID, Auth0, Okta, Google Workspace. Used for SSO and federated identity.

- **External APIs** — customer systems with webhook or REST interfaces that could receive project updates.

The question this ADR answers: **which, if any, of these does the Submittal Tracker integrate with in v1?**

A related distinction must be preserved throughout: **external business integrations are different from external infrastructure.** The application depends on external infrastructure in any deployment — SQL Server (possibly cloud-hosted), secret storage (Azure Key Vault or environment variables), file storage (possibly Azure Blob), observability tooling (possibly Application Insights). These are *hosting concerns*: they are chosen at deployment time, configured via the deployment's configuration, and replaced without changing application code. They are not integrations in the sense this ADR uses the term.

An **integration** requires application code that speaks the external system's protocol — API calls, OAuth flows, webhook handlers, retry logic for external failures, schema adapters for external data models. The application's business logic becomes aware of the external system. This awareness is the cost this ADR is deciding whether to pay.

## Decision

**The Submittal Tracker has no external business integrations in v1. The application is self-contained.**

Four rules:

1.  **No outbound calls to external business systems.** The application does not call Procore, Autodesk Construction Cloud, Bluebeam, SharePoint, Box, or any construction-industry platform. It does not call external payment processors, external identity providers, or external notification services.

2.  **No inbound webhooks or external API surface.** The application does not expose an API for external systems to call. It does not accept webhooks. Its HTTP surface is for the browser-based frontend only.

3.  **No email delivery.** Confirmation, notification, password reset, and reminder emails are all out of scope. Password resets are admin-driven (BM §7.4). Reminders are in-application only (ADR-0008). Confirmations are rendered in the UI.

4.  **External infrastructure is not a business integration.** The application may connect to SQL Server, use cloud file storage via the file-storage abstraction (ADR-0007), read secrets from a vault, and emit telemetry to an observability backend. These are configured at deployment time and do not require application code to speak a specific vendor's protocol.

**Rejected variants:** integrating with Procore as the "primary" construction platform (locks the application into one vendor's ecosystem and requires vendor-specific code that has no current consumer); integrating with all common platforms (the "universal integration" trap — each integration would be maintained, tested, and kept current indefinitely for no demonstrated benefit); email-only integration via a third-party service (adds a delivery dependency for notifications the application does not yet need to send); SSO via an external identity provider (deferred by ADR-0006, not rejected — the correct answer when the organization's identity strategy requires it).

## Alternatives Considered

**Integrate with Procore**

Procore is the most widely used construction management platform. Integration could mean importing project structures, exporting approved submittals, or syncing document status.

**Not chosen.** Integration with a specific platform is a strategic commitment, not a technical convenience. It requires:

- Access to the platform's API (a commercial relationship, not just technical capability).

- Ongoing maintenance as the platform's API evolves.

- Vendor-specific data transformation code in Application.

- A user base that already uses Procore and wants the data synchronized.

None of these conditions exist in v1. The application is a standalone submittal tracker; it does not assume the tenant uses any particular construction platform. If a customer later asks for Procore integration, that becomes a decision with concrete constraints — not a speculative addition now.

**Integrate with Autodesk Construction Cloud (or Any Alternative Platform)**

The same reasoning as Procore, applied to a different vendor.

**Not chosen.** Choosing one platform over another would be a business decision driven by customer demand, not an architectural one. Deferring the choice preserves optionality.

**"Universal" Integration (Multiple Platforms)**

Integrate with several common platforms simultaneously, providing the tenant with flexible connectivity.

**Not chosen.** Each platform integration is a distinct cost, and maintaining multiple integrations multiplies that cost. A "universal" integration layer becomes a small product in itself — a data transformation engine, a common schema, per-vendor adapters, per-vendor failure handling. This is a significant investment that has no justification until a customer's actual requirements demonstrate that the value exceeds the cost.

**Email Delivery (SMTP, SendGrid, Mailgun, SES)**

Send notification emails, password reset emails, digests, and reminders through an external email service.

**Not chosen.** Email delivery is a specific kind of external integration with its own characteristics:

- **Delivery is best-effort.** External email services accept messages but cannot guarantee delivery. Applications that rely on email must handle "message queued but never delivered" — either by retrying (background job, excluded by ADR-0008) or by providing alternative in-application channels.

- **Credentials and domain verification.** Sending email requires SMTP credentials, SPF/DKIM/DMARC configuration, and a verified sending domain — none of which is current infrastructure.

- **Content is sensitive.** Notification emails containing submittal details, reviewer notes, or project information must be handled with the same security concerns as in-application display. This is real work, not a trivial "just add a SendGrid key."

- **No current consumer.** The v1 workflow (submittal submission, review, decision, acknowledgement) completes through the application's UI. Users do not need emails to complete the workflow — they see the state in the dashboard.

When email delivery becomes a real requirement (see Revisit When), it will be evaluated as its own decision — including the choice of mechanism (SMTP server, third-party service, or a self-hosted mail server), the delivery-guarantee strategy, and the reconciliation with ADR-0008's "no background jobs" rule.

**External Identity Provider (SSO)**

Delegate authentication to Azure Entra ID, Auth0, Okta, or another provider via OAuth 2.0 / OIDC.

**Deferred, not rejected.** This decision was already made in ADR-0006 (the "External Identity Provider" alternative, deferred). It is mentioned here because it is a common integration that a reader of this ADR might expect to be covered.

The deferral reasoning is unchanged: the v1 deployment uses [ASP.NET](https://asp.net/) Core Identity directly, and the organization has not adopted an external identity provider. If the organization later adopts SSO — for its own applications or for its customers' — that migration becomes its own decision.

**Payment Processing**

Integrate with Stripe, PayPal, or another payment provider for billing.

**Not applicable.** The application is single-tenant (ADR-0009); there is no SaaS billing model. Payment processing is not a v1 feature, not because it was rejected but because the deployment model precludes it. If the deployment model later evolves to a multi-tenant SaaS offering (per ADR-0009's Revisit When), payment processing becomes a decision at that time.

**Inbound Webhook Endpoints**

Expose webhook endpoints for external systems to notify the application of changes.

**Not chosen.** Webhook endpoints are the mirror image of outbound integrations — they require application code to parse external payloads, verify signatures, and handle external failures. They are not useful without an external system that has been integrated (see the platform integrations above). The reasoning about self-containment applies symmetrically.

## Rationale

The application's v1 value comes from replacing spreadsheets and email with a structured submittal workflow inside one organization. That value does not require reaching into other systems — it requires a well-designed submittal lifecycle, which the application provides.

Integrations are not free. Each one:

- **Couples the application to an external system's evolution.** When the external API changes, the application must change with it.

- **Adds a failure mode.** External systems go down; integrations must handle timeouts, retries, and partial failures. In a synchronous, request-bound application (ADR-0008), each external failure becomes a user-visible failure of the request.

- **Expands the security surface.** External credentials, external data exchanges, and external authentication flows are all attack surfaces that must be designed, implemented, and maintained.

- **Requires integration testing infrastructure.** Testing an integration means testing against the external system (or a realistic mock), which is a different testing discipline from testing the application in isolation.

- **Costs time that could be spent on the core workflow.** Every hour spent maintaining an integration is an hour not spent on submittal lifecycle robustness, admin tooling, or performance.

Deferring integrations until a concrete requirement exists has three specific benefits:

- **The right integration is chosen.** A future integration can be designed against the specific external system the customer uses, rather than guessed at now.

- **The right mechanism is chosen.** Some integrations are synchronous API calls; others are webhook-driven; others are periodic batch exports. The choice depends on the external system and the data's nature, neither of which is known in advance.

- **The scope is bounded.** An integration added to solve a specific problem is easier to justify, design, and maintain than a "flexible integration framework" built speculatively.

## Consequences

### Positive

- The application is self-contained. Its only external dependencies are infrastructure (database, secret storage, optional cloud storage, optional telemetry).

- Operational complexity is reduced. There are no external credentials, no external service outages, no external API versions to track.

- The security surface is bounded. There are no external OAuth flows, no webhook signature validation, no external data exchange beyond what's configured at deployment.

- Integration testing is not required. The application's tests validate the application; there is no external system to simulate.

- The deployment can run in air-gapped or low-connectivity environments (subject to database and storage availability).

- The v1 workflow is complete without any external interaction — the user's full interaction is with the application.

### Negative

- Data entered into the application is not automatically shared with other systems. If a customer also uses Procore or Autodesk Construction Cloud, submittal data lives in both places and requires manual duplication. Mitigation: not a v1 requirement; becomes a decision when a customer asks.

- No email notifications means users must check the application to see their action items. Mitigation: dashboards and in-application reminders (ADR-0008) surface action items without email; the business model records reminders as in-application, not pushed.

- Password reset requires admin intervention (BM §7.4). Mitigation: accepted in v1; SSO via an external provider would be the natural path if self-service password reset becomes a requirement.

- No SSO means users maintain a separate credential for this application. Mitigation: accepted; the organization's identity strategy may eventually require SSO (see ADR-0006).

- Data is not available to external analytics or reporting systems without manual export. Mitigation: the submittal log export (Excel) is the current mechanism; if a reporting integration becomes necessary, it becomes its own decision.

## Revisit When

- **A customer concretely requests integration with a specific external system.** The most likely candidates are Procore or Autodesk Construction Cloud if the tenant already uses them, or a corporate SSO provider if the organization has adopted one.

- **The organization adopts an external identity provider.** ADR-0006 defers this decision; when that decision is made, it becomes a live external integration.

- **Email delivery becomes a requirement** — for outbound notifications, self-service password reset, or digest emails. This decision would also interact with ADR-0008's "no background jobs" rule, since email delivery typically requires queuing or scheduling.

- **An inbound API or webhook endpoint becomes necessary** — for external systems to call the application, for a customer's own integration tooling, or for a mobile client.

- **The deployment model evolves to multi-tenant SaaS (ADR-0009).** A SaaS offering would require payment processing, likely SSO, likely automated onboarding — each its own integration decision.

- **A regulatory or contractual requirement mandates integration with a specific system.** Some projects require submittal data to flow into an owner-mandated construction management platform; if such a requirement appears, an integration becomes a first-class feature.

- **The application's data needs to be visible in a corporate data warehouse or BI tool.** This is a common pressure point; the response could be a periodic export (batch integration) rather than a real-time API integration, and the choice belongs in a future decision.

None are currently active.

## Open Questions

None.

**End of ADR-0010.**
