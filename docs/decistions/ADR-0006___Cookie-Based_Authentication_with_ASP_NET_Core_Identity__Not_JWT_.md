# ADR-0006: Cookie-Based Authentication with [ASP.NET](https://asp.net/) Core Identity (Not JWT)

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** The authentication mechanism for user sessions, and where the authenticated principal is carried between requests  
**Related:** ADR-0005, ADR-0012

**Decision drivers:**

- Sessions must be revocable immediately when a user is deactivated (BM §7.4).

- XSS must not be able to exfiltrate the session credential.

- The application is server-rendered MVC — there is no SPA, no mobile client, and no external API consumer.

- Authentication must use the platform's default integration with [ASP.NET](https://asp.net/) Core Identity.

## Context

Users must authenticate before accessing any protected functionality. Two mainstream mechanisms exist:

- **Cookie-based session authentication** — the server issues a signed cookie after successful login; the browser sends it on every request; the server validates it against a server-side record (or its own signature).

- **JWT bearer tokens** — the server issues a signed token after successful login; the client carries it (typically in localStorage or sessionStorage) and includes it in an Authorization header on every request; the server validates the token's signature and claims.

Both are secure when implemented correctly. The choice depends on the deployment shape, client types, and security requirements of the specific application. This ADR decides which mechanism the Submittal Tracker uses.

## Decision

**Cookie-based authentication via [ASP.NET](https://asp.net/) Core Identity.** No JWT, no token-based mechanism.

Four rules:

1.  **Identity is configured with cookie authentication.** services.AddIdentity\<ApplicationUser, IdentityRole\<Guid\>\>() — the default — configures cookie-based sign-in. No AddJwtBearer is called.

2.  **The cookie is** HttpOnly**,** Secure **(in production), and** SameSite=Strict**.** JavaScript cannot read it; it is sent only over HTTPS; it is not sent with cross-site requests.

3.  **Idle expiration is 60 minutes; sliding renewal extends the session on activity.** Explicit logout ends the session immediately.

4.  **Sign-in, sign-out, and password change use the standard** SignInManager **/** UserManager **APIs** — PasswordSignInAsync, SignOutAsync, ChangePasswordAsync. No custom token issuance, no custom claims construction beyond what Identity emits by default.

**Rejected variants:** JWT bearer tokens (the strongest alternative — see Alternatives Considered); JWT with a revocation list (a "stateless" token whose validity is checked against server state is session state by another name, with extra infrastructure); a custom authentication mechanism (not built on Identity, requiring the project to reimplement password hashing, lockout, and cookie security correctly); an external identity provider (deferred — see Alternatives Considered, not rejected).

## Alternatives Considered

**JWT Bearer Tokens**

Issue JWTs on login; the client carries them in an Authorization header; the server validates the signature and claims on each request.

**Not chosen.** JWT is the right mechanism for the problem it was designed for — authenticating requests to APIs consumed by clients the server does not control (SPAs, mobile apps, third-party consumers). This application has none of those clients: it is a server-rendered MVC application, and the only client is the browser rendering pages from the server. The specific advantages JWT would offer in a broader deployment do not apply here:

- **Statelessness across instances.** JWT allows multiple application instances to validate requests without shared session state. This deployment is single-instance; the benefit is unused.

- **Cross-origin clients.** JWT allows SPAs and mobile apps on different origins to authenticate. This deployment has one origin, rendering MVC pages.

- **Federated identity.** JWT is the standard carrier for tokens from external identity providers (OAuth/OIDC). This deployment uses [ASP.NET](https://asp.net/) Core Identity as the sole provider.

Three specific costs would be introduced by switching to JWT:

- **Delayed revocation.** A JWT remains valid until it expires, regardless of whether the user has been deactivated. Immediate revocation — required by BM §7.4 for user deactivation — requires a revocation list, which reintroduces server-side session state and, in effect, becomes a session cookie implemented less well. Cookies, being validated against a server-side record, revoke on the next request.

- **XSS exfiltration surface.** JWTs stored in localStorage or sessionStorage are readable by any JavaScript running on the page. A single XSS vulnerability becomes full session hijacking. HttpOnly cookies are invisible to JavaScript — an XSS vulnerability in this deployment cannot directly exfiltrate the session credential (though it can perform actions on the user's behalf while the page is compromised).

- **Bypassing Identity's default flow.** [ASP.NET](https://asp.net/) Core Identity is designed around cookies. Using JWT with Identity requires AddIdentityCore plus AddJwtBearer — a less-traveled configuration path with more integration points to verify and maintain.

The cost of staying with cookies — the need for CSRF protection — is already being paid by the architecture for other reasons (application state-changing endpoints use anti-forgery tokens regardless, per the architecture document's security section).

**External Identity Provider (OAuth 2.0 / OIDC)**

Delegate authentication to an external identity provider (Azure Entra ID, Auth0, Okta, or similar). Users authenticate through the provider; the application validates the resulting tokens or session.

**Deferred, not rejected.** This is the correct choice if the project later needs any of:

- **Single sign-on across multiple applications** — users log in once for the whole organization.

- **Multi-factor authentication** without implementing it in-house.

- **Federated identity** across organizational boundaries (e.g., subcontractor users from another company logging in with their own credentials).

- **Regulatory or corporate policies** requiring centralized identity management.

None of these conditions exist in v1. The business model establishes a tenant-only deployment with a small number of internal users; [ASP.NET](https://asp.net/) Core Identity with cookie sessions is fully adequate. The architecture is compatible with a future migration to an external provider (the composition root would add AddMicrosoftIdentityWebApp or the equivalent, and the rest of the application would be unchanged because authorization reads through ICurrentUserService). That migration belongs to a future ADR, not this one.

**Custom Token-Based Session**

Build a session mechanism from scratch — issue a signed opaque token after login, store it in a cookie or header, validate against a server-side table.

**Not chosen.** Every one of Identity's security-critical features (password hashing per current recommendations, lockout, cookie signing keys, security stamps) would have to be reimplemented correctly. The mechanism duplicates Identity's cookie flow without Identity's maturity. The project prefers to use the platform's implementation of a well-understood problem.

## Rationale

Cookie-based authentication with Identity is the default shape of a server-rendered [ASP.NET](https://asp.net/) Core application. It fits because:

- **The client type matches.** A browser rendering server-side pages sends cookies automatically; there is no client-side token storage to manage, no token-refresh flow, no header construction in JavaScript.

- **Revocation is immediate.** A deactivated user's next request fails validation. There is no window during which a revoked user retains access.

- **The credential is out of JavaScript's reach.** HttpOnly prevents XSS from reading the cookie; SameSite=Strict prevents cross-site requests from attaching it; Secure prevents transmission over HTTP.

- **The integration is the platform's default.** Identity is built on cookies. Choosing cookies uses the framework as designed, not around it.

The trade-offs are real — CSRF protection is required, sessions are per-instance, and the application cannot serve a mobile client without adding a separate token mechanism later. Each is acceptable for this deployment, and each is either already mitigated or can be revisited without disturbing the rest of the architecture.

## Consequences

### Positive

- Immediate revocation on deactivation — required by the business model.

- HttpOnly + SameSite=Strict + Secure together eliminate the most common session-theft vectors.

- Uses [ASP.NET](https://asp.net/) Core Identity's default flow, minimizing customization surface.

- No token-refresh flow, no client-side token storage, no Authorization header construction.

- Sign-out is immediate and complete (server-side session record invalidated).

### Negative

- CSRF protection is required on every state-changing request. Mitigation: \[AutoValidateAntiforgeryToken\] is applied globally (see Architecture Design §14.5); the cost is already paid across the application.

- Sessions are validated server-side, so scaling to multiple instances would require either sticky sessions or a shared session store. Mitigation: the deployment is single-instance in v1; a future multi-instance deployment would address this explicitly.

- The authentication mechanism is unsuitable for future non-browser clients (mobile app, third-party API consumer). Mitigation: if such a client is added, it would authenticate via a separate mechanism (JWT or OAuth/OIDC) alongside the cookie-based flow for the browser — not replacing it.

- Idle expiration is 60 minutes; users are not refreshed silently beyond this without activity. Mitigation: sliding renewal resets the timer on each request; the timeout is aligned with typical internal-tool usage.

## Revisit When

- A non-browser client is added (mobile app, API consumer, CLI tool) that requires its own authentication mechanism.

- The deployment scales to multiple instances and sticky sessions are not acceptable — a shared session store or a switch to JWT becomes worth evaluating.

- The organization adopts an external identity provider (SSO, MFA, federated identity) — migration to OAuth 2.0 / OIDC via [ASP.NET](https://asp.net/) Core Identity's external-login support becomes the correct direction.

- Immediate revocation is relaxed and long-lived tokens become acceptable — a re-evaluation of JWT's statelessness benefits would be justified.

- A regulatory requirement mandates token-based authentication (uncommon, but possible in some audit regimes).

None are currently active.

## Open Questions

None.

**End of ADR-0006.**
