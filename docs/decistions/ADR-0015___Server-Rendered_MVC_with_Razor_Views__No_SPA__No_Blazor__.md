# ADR-0015: Server-Rendered MVC with Razor Views (No SPA, No Blazor)

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** The UI delivery model — how server and client interact to present the application  
**Related:** ADR-0001, ADR-0004, ADR-0006

**Decision drivers:**

- The application is a form-driven internal tool; the primary interaction is data entry and display, not rich interactivity.

- Deployment must remain a single deployable unit (ADR-0009); a client-side build pipeline and API surface add operational complexity that has no consumer in v1.

- The team is small; every additional UI technology is a skill to maintain and a surface to test.

- Authentication is cookie-based (ADR-0006); a server-rendered UI leverages that flow naturally, without a token-in-JavaScript pattern.

- The Requirements Document (RD §2.1) specifies [ASP.NET](https://asp.net/) Core MVC with Razor Views as the platform. This ADR records the architectural reasoning for that choice — the alternatives evaluated, the trade-offs accepted, and the conditions under which it would be revisited.

## Context

The UI presents projects, submittals, revisions, reviews, decisions, and acknowledgements. The interactions are:

- Forms that submit data (create project, submit revision, record decision).

- Lists that filter, sort, and paginate.

- Detail pages that display related data.

- Confirmation dialogs and validation feedback.

- Dashboard with reminder summaries.

None of these interactions require rich client-side state, real-time collaboration, offline capability, or mobile-native presentation. The user works in a browser; the interactions are dominated by reading structured data and submitting forms.

Within [ASP.NET](https://asp.net/) Core, three UI models exist: MVC with Razor Views, Razor Pages, and Blazor (Server or WebAssembly). Outside [ASP.NET](https://asp.net/) Core, any SPA framework (React, Vue, Angular) can pair with a backend API. Each has different characteristics for interactivity, deployment, authentication, and skill requirements.

The question this ADR answers: **which UI delivery model does the Submittal Tracker use in v1, and what does that choice commit the project to?**

## Decision

**The Submittal Tracker uses server-rendered [ASP.NET](https://asp.net/) Core MVC with Razor Views. No SPA, no Blazor.**

Four rules:

1.  **Every page is a server-rendered Razor view.** Navigation is HTML link-based routing. Form submissions are POST requests. The browser receives HTML, not JSON.

2.  **JavaScript is minimal and non-essential.** Bootstrap 5 provides layout and components. jQuery provides unobtrusive validation and Bootstrap plugin behavior. Small custom JavaScript handles modal confirmations and a few UX niceties. No SPA framework, no TypeScript, no npm build step, no client-side router, no client-side state management.

3.  **Authentication uses cookie-based sessions.** The browser sends the cookie with every request; the server renders the page based on the authenticated user. There is no token-in-JavaScript pattern, no Authorization header construction, no client-side session state.

4.  **The Application layer is UI-agnostic.** Controllers invoke Application services and map DTOs to view models. Whether the UI is server-rendered, Blazor, or SPA, the Application layer is unchanged. The UI choice sits above Application.

Concrete structure (controllers per module, view models, Razor layout, anti-forgery handling, client-side assets) is specified in Presentation Design.

**Rejected variants:** Blazor Server (persistent SignalR connection, server-side circuit state, additional infrastructure); Blazor WebAssembly (WASM download, API surface, separate authentication flow); Razor Pages (nearly equivalent — see Alternatives for the honest comparison); SPA + API (frontend build pipeline, JSON API, dual authentication mechanism, dual framework surface); HTMX/Alpine.js enhancement (the application's interactivity is bounded enough that plain form submissions suffice).

## Alternatives Considered

**Blazor Server**

Render the UI on the server, but maintain a persistent SignalR connection to update the UI interactively without full page reloads. C# runs on both server and client (the client is a thin JS shim).

**Not chosen.** Blazor Server is the strongest alternative within [ASP.NET](https://asp.net/) Core. Its advantages:

- **Rich interactivity without JavaScript.** Every interaction is C#.

- **Single language across the stack.** No context switching between C# and JS.

- **Server-side state.** No client state to synchronize.

Its costs for this project:

- **Persistent connection requirement.** Every user holds an open SignalR connection for the duration of their session. For a small user base this is fine; for a larger one it becomes a scaling dimension (circuit state on the server, connection management, reconnection logic).

- **Server-side circuit state.** Each user session holds server-side state, which means scaling out requires either sticky sessions or a distributed circuit store. The current deployment is single-instance, so this is deferred — but choosing Blazor Server forecloses simple scaling later.

- **Infrastructure for interactivity that is not needed.** Blazor Server is designed for applications that need real-time UI updates. This application's interactions complete in a single request-response cycle; the persistent connection carries no value.

- **Learning curve.** Blazor has its own component model, lifecycle, and state management. For a team already fluent in MVC, adopting Blazor is an investment that buys interactivity the application does not require.

Blazor Server is the right choice for applications that need rich interactivity without leaving C# — dashboards with live updates, chat, real-time collaboration tools. It is not the right choice for form-driven CRUD workflows where interactivity is bounded.

**Blazor WebAssembly**

Compile C# to WebAssembly and run it in the browser. Interactivity is fully client-side; the backend provides an API.

**Not chosen.** Blazor WASM brings client-side execution benefits (offline capability via service workers, no server round-trip for UI updates) at significant costs:

- **Large initial download.** The .NET runtime plus application assemblies are several MB, which is significant for a first page load and cannot be reduced to typical SPA bundle sizes.

- **API surface required.** The backend becomes an API — JSON endpoints, serialization, and authorization at the API layer separate from any UI layer.

- **Separate authentication model.** The cookie-based flow does not naturally support a WASM client. Typically requires JWT or OIDC — which reverts to ADR-0006's rejected JWT alternative.

- **Debugging complexity.** WASM debugging is more involved than server-side debugging; tooling is less mature.

Blazor WASM is the right choice for applications that need offline-first interactivity or that want to reuse .NET code on the client (e.g., shared domain logic). Neither applies here.

**Razor Pages**

[ASP.NET](https://asp.net/) Core's page-focused UI model. Each page has a .cshtml file and a .cshtml.cs code-behind with handlers for GET/POST. No controllers, no actions.

**Not chosen — but close.** Razor Pages is nearly equivalent to MVC for this project's needs, and Microsoft's current guidance recommends Razor Pages as the default for page-focused apps. The reasons for choosing MVC over Razor Pages are pragmatic, not structural:

- **Controller-action model aligns with per-module services.** Each MVC controller corresponds to a module; each action corresponds to a use case. This maps directly to the Application layer's structure (one service per module, one method per use case). Razor Pages is page-focused, not use-case-focused; the mapping is looser.

- **Shared cross-page behavior.** MVC's filters, attributes, and cross-controller conventions apply uniformly. Razor Pages has similar mechanisms but they are page-scoped; sharing logic across pages is more ad-hoc.

- **Team familiarity.** The team is more fluent in MVC conventions. Not a technical advantage — a productivity one.

The choice between MVC and Razor Pages is a genuine preference. If the project's shape shifted toward page-centric scenarios (many distinct pages, low cross-page logic), Razor Pages would be the better choice. If it shifted toward action-heavy scenarios (many state-changing operations across shared pages), MVC would remain the better choice. The current project is closer to the second shape.

**SPA (React, Vue, Angular) + Backend API**

Split into two applications: a frontend SPA that renders the UI and calls a backend API for data.

**Not chosen.** The SPA architecture is a genuine alternative and the most common modern default. Its costs for this project:

- **Two deployment units.** The SPA requires a frontend build pipeline (npm, Vite/webpack, TypeScript, bundling) and independent deployment. The backend becomes an API. Deployment is now two coordinated deployments.

- **API surface.** Every use case becomes an HTTP endpoint. Authorization is enforced at the API level independently of any UI logic. The Application layer is unchanged, but a new API layer wraps it.

- **Authentication complexity.** The cookie flow does not naturally work for a separate SPA origin. The SPA uses either JWT (rejected by ADR-0006) or cookie + CORS + CSRF, both of which require careful configuration.

- **Two framework surfaces.** The frontend has its own framework (routing, state, component library, testing) maintained alongside the backend. For a small team, this doubles the technology footprint.

- **SEO is not a driver.** SPAs offer SEO benefits for public sites. This is an internal tool; there is no public SEO concern.

SPAs are the right choice for applications that:

- Need rich client-side interactivity (an editor, an analytics dashboard with live updates, a real-time collaboration tool).

- Serve multiple clients (web + mobile) from a single backend.

- Need offline capability.

None of these apply.

**HTMX or Alpine.js Enhancement**

Keep server-rendered HTML but add lightweight interactivity via HTMX (HTML-over-the-wire) or Alpine.js (in-page reactivity). Partial page updates without a full SPA.

**Not chosen — but close.** These are legitimate modern alternatives that provide interactivity without a full SPA. Their advantages:

- **Minimal JavaScript.** HTMX uses HTML attributes; Alpine.js is a small declarative framework.

- **Server-rendered HTML.** Pages remain server-rendered; the client is enhanced.

- **No build pipeline.** No npm, no TypeScript, no bundler.

Their costs for this project:

- **Interactivity the application does not require.** The primary interactions — form submissions, filters, pagination — are well-served by plain HTML forms and server-side rendering. HTMX's benefit comes from in-place updates; the application's interactions do not require them.

- **An additional convention layer.** Even lightweight frameworks introduce conventions (hx-\* attributes, x-\* directives) that must be learned and maintained. For bounded interactivity, this is real cost without clear benefit.

HTMX and Alpine.js become the right choice when the application needs interactivity that exceeds plain forms but does not justify a SPA — live search-as-you-type, in-place editing, multi-step wizards without full page reloads. None are in current scope. If they emerge, HTMX is the first alternative to evaluate before reaching for Blazor or a SPA.

## Rationale

The choice reflects four judgments:

**1. The application's interactivity does not require a client-side framework.** Form submissions, list filtering, pagination, and confirmation dialogs are naturally expressed in HTML and server-side rendering. Adding a framework — Blazor, SPA, or HTMX — buys interactivity the application does not need, at costs the application would have to pay.

**2. Single deployment and single framework simplify operations.** A server-rendered MVC application is one deployment, one build, one framework, one set of dependencies. A SPA adds a second deployment and a second framework; Blazor Server adds a persistent connection and server-side circuit state; Blazor WASM adds a large download and API surface. For a small team, the operational cost of these alternatives is real and ongoing.

**3. Cookie authentication works naturally with server-rendered UI.** ADR-0006 chose cookie-based authentication; the server-rendered MVC model consumes it naturally. The browser sends the cookie with every request; the server renders the page based on the authenticated user. There is no JavaScript-side session state, no token-in-localStorage pattern, no Authorization header construction. The two decisions reinforce each other.

**4. Server-rendered MVC is the framework's default and the team's fluency.** [ASP.NET](https://asp.net/) Core MVC with Razor is the most thoroughly documented UI model in the .NET ecosystem. Every common task — routing, validation, authorization, form submission — has a canonical answer. The team is fluent in this model. The result is faster delivery and fewer mistakes than adopting a less-familiar alternative.

## Consequences

### Positive

- **Single deployment, single build, single framework.** No frontend build pipeline, no separate frontend deployment, no API surface. Operations remain simple.

- **Cookie authentication works naturally.** No token flow, no cross-origin configuration, no CSRF issues beyond the standard anti-forgery tokens already part of MVC forms.

- **Every interaction is a standard HTTP request-response cycle.** Debugging is straightforward — view the request, view the response, view the rendered page. No client-side state to inspect, no network tab investigation of API calls.

- **Server-side rendering is fast on first load.** No WASM download, no JS bundle to parse, no client-side router to initialize. The page is HTML and renders as it arrives.

- **Accessibility is the platform's default.** Standard HTML controls, semantic markup, and progressive enhancement are the MVC model's natural output.

- **The Application layer is decoupled from the UI.** If the UI model changes later (e.g., adding an API for a mobile client), the Application layer is unchanged — the same property ADR-0003 and ADR-0004 established for persistence and orchestration.

- **Team productive immediately.** No framework adoption cost, no learning curve beyond the standard MVC conventions.

### Negative

- **Full page reloads for every interaction.** Pagination, filtering, and navigation all reload the entire page. This is slower than a SPA's client-side routing, though acceptable for an internal tool where interactions are infrequent and pages are not heavy. Mitigation: partial updates via standard MVC features (returning partial views via AJAX) can be added where UX justifies the cost.

- **Rich interactivity requires more JavaScript as needs grow.** If the application later needs in-place editing, live search, or real-time updates, the plain MVC model must be enhanced — with HTMX, Alpine.js, or a small custom JS layer. Mitigation: HTMX is available as a natural next step if and when the need arises; the Application layer is unchanged.

- **No offline capability.** A server-rendered application requires connectivity; no service worker, no offline cache. Mitigation: not a v1 requirement; not a plausible future one for an internal tool used in office environments.

- **Not suitable for a mobile client without additional work.** A mobile app cannot use the cookie-based session easily. Mitigation: mobile is not in v1 scope; if it becomes a requirement, a separate API for the mobile client would be introduced alongside the server-rendered UI — not replacing it.

- **No SEO benefits.** Server-rendered MVC can be SEO-friendly, but the application is an internal tool with no public audience. Not a concern.

- **Testing is via HTTP-level integration tests, not component tests.** Testing a Razor view's rendering requires a full HTTP pipeline (WebApplicationFactory). A SPA can test components in isolation. Mitigation: the Application layer's unit tests cover the business logic; integration tests cover the rendered output for key flows. This is the standard trade-off for server-rendered applications.

## Revisit When

- **Interactivity requirements grow beyond what plain forms support.** Live search, in-place editing, drag-and-drop scheduling, real-time in-page notifications — each of these suggests HTMX, Alpine.js, or (for substantial interactivity) Blazor. The decision would be reevaluated when the specific feature appears.

- **A mobile or desktop client becomes a first-class requirement.** A second client for the same business logic would justify a backend API alongside the server-rendered UI, or a complete UI shift.

- **Offline capability becomes a requirement.** Service workers and offline caching require a client-side application model; server-rendered MVC cannot provide offline interactivity.

- **The team's skill profile changes substantially.** If the team acquires strong React/TypeScript expertise, the SPA alternative's costs decrease relative to its benefits — a signal to re-evaluate for future features, not for existing ones.

- **Performance requirements change.** If page load times for large datasets become a measured problem and partial updates would meaningfully improve them, HTMX or a similar approach becomes worth implementing for specific views.

- **[ASP.NET](https://asp.net/) Core's default UI model shifts.** If Microsoft's recommendations and templates move substantially toward Razor Pages or Blazor, ecosystem momentum matters for future maintainability.

- **The application's audience changes.** A public-facing version, a customer-facing version, or a customer-facing web presence would shift the SEO, accessibility, and interactivity considerations.

None are currently active.

## Open Questions

None.

**End of ADR-0015.**
