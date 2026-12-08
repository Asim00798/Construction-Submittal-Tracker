# Construction Submittal Tracker

## Presentation Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Presentation Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.1 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Web Layer Architecture Design v1.0, Domain Design v1.0, Application Design v1.3, ADR-0001, ADR-0004, ADR-0013, ADR-0015 |
| **Supersedes** | Presentation Design v1.0 §2–§4 (structure, controller design, view organization) |
| **Position in Document Set** | Document 6 of 8 |

---

## 1. What Is Presentation Design?

The Presentation layer is the HTTP surface. It receives requests, binds them to typed inputs, invokes Application services, maps results to view models, and renders Razor views. It also owns the composition root — the single `Program.cs` entry point where every layer's services are wired into the DI container and the middleware pipeline is assembled.

### What Presentation Design Covers

- Controller design conventions within the workflow-based structure.
- Controller-to-service interaction patterns.
- View model design and DTO-to-view-model mapping.
- Razor layout, partial, and anti-forgery conventions.
- The three-tier sharing discipline for views and view models.
- Client-side asset strategy.
- Error page design and error flow.
- The composition root — service registration, `Program.cs` structure, middleware pipeline order, startup sequence, and Serilog integration.

### What Presentation Design Does Not Cover

- **Folder organization, workflow slicing, and structural decisions** — owned by the Web Layer Architecture Design Document v1.0.
- **Specific routing configuration, view-location mechanism, and framework-specific implementation details** — owned by Technical Design.
- Business logic — Application Design and Domain Design.
- Persistence — Application Design (contracts) and Infrastructure Design (implementations).
- Authentication, identity management, and authorization — Security Design.
- File storage — File Storage Design.
- The lifetime choices for services registered by Application, Infrastructure, Security, or File Storage — those live in their respective documents. Presentation Design covers only the composition-level view of which extension methods are invoked and in what order.

---

## 2. Traceability and Constraints

### 2.1 Traceability

| Section | Derived from |
|---|---|
| §3 Controller Design Conventions | Architecture Design §3.2, §9; Web Layer Architecture Design §2, §3 |
| §4 Controller-to-Service Interaction | Architecture Design §3.6 |
| §5 View Model Design | Architecture Design §9; Web Layer Architecture Design §3, §4 |
| §6 DTO-to-View-Model Mapping | Architecture Design §9 |
| §7 Razor Layout, Partials, and Sharing | Architecture Design §9; Web Layer Architecture Design §3, §4 |
| §8 Anti-Forgery Token Handling | Architecture Design §6.7, §14.5 |
| §9 Client-Side Asset Strategy | Architecture Design §9 |
| §10 Error Page Design and Error Flow | Application Design §4.2; Web Layer Architecture Design (routing decisions) |
| §11 Composition Root | Architecture Design §4.2, §14.4, §14.5 |

### 2.2 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | Presentation depends on Application and on Infrastructure at the composition root only. No controller or view references Infrastructure types (with the single documented authentication exception). | Architecture Design §3.7.4 |
| C-02 | Controllers are thin. They bind, invoke, map, return. No business logic, no persistence access. | Architecture Design §9.2 |
| C-03 | Controllers never access the DbContext, repositories, or any persistence type. All reads go through query services; all writes go through feature services. | Architecture Design §9.2; ADR-0004 (amended) |
| C-04 | Cookie-based authentication. Not JWT, not token-based. | Architecture Design §6.1 |
| C-05 | CSRF protection is mandatory. Anti-forgery token generation and validation on all state-changing requests. | Architecture Design §14.5 |
| C-06 | Server-rendered Razor views. No SPA framework, no client-side router. | Architecture Design §9.5; ADR-0015 |
| C-07 | HTTPS enforced. HTTP requests redirect to HTTPS. | Architecture Design §14.5 |
| C-08 | Controllers are organized by **workflow** — not by atomic MVC action, not by feature as a whole. | Web Layer Architecture Design §2 |
| C-09 | Attribute routing is used for all workflow actions, decoupling URLs from controller names. | Web Layer Architecture Design §6.1 |
| C-10 | Three-tier sharing model: workflow slice → feature `_Shared/` → global `Shared/Views/`. | Web Layer Architecture Design §4 |

---

## 3. Controller Design Conventions

| # | Convention |
|:---:|---|
| CO-01 | Controllers are thin — bind the request, invoke an Application service, map the result to a view model, return the view. |
| CO-02 | Controllers are organized by **workflow** (per Web Layer Architecture Design §2). Each workflow controller owns a coherent set of actions that share role, state preconditions, and UI concerns. |
| CO-03 | Controllers use **attribute routing** on every action. URLs follow `{resource}/{identifier}/{action}` and remain stable when controllers are renamed or regrouped (Web Layer Architecture Design §6.1). |
| CO-04 | Controllers declare `[Authorize(Policy = "...")]` at the class level, matching the workflow's role. Any action that requires a different policy overrides at the method level. |
| CO-05 | Controllers never access persistence. They never inject the DbContext, repositories, or any persistence-framework type. |
| CO-06 | Controllers do not contain business logic. Validation, orchestration, and rule enforcement all live in Application and Domain. |
| CO-07 | Controllers perform **data scoping** (list filtering, dropdown population, detail-view access checks) but **not authorization**. Authorization is enforced by policy attributes and Application-layer checks. Data scoping returning 404 for non-members is a display concern; it is not a substitute for authorization (see §4.4). |
| CO-08 | Controllers log at `Information` level on successful operations where user action is significant (login, workflow transitions), and at `Warning` for expected workflow state mismatches (attempting an action that the current submittal status does not permit). Unhandled exceptions are logged at `Error` by the global exception middleware — controllers do not catch and log exceptions themselves. |
| CO-09 | Controllers return HTML-rendering views for browser-facing endpoints, and error views via the global exception flow (§10). ProblemDetails is not used directly by controllers — when JSON content is negotiated, the global exception middleware (§10.2) produces it. |

---

## 4. Controller-to-Service Interaction Pattern

Every controller action follows one of these patterns:

### 4.1 Read Pattern

1. Bind inputs from the request.
2. Invoke the query service for the feature.
3. Map the DTO to a view model.
4. Return the view.

### 4.2 Write Pattern

1. Bind inputs from the form.
2. If model state is invalid, re-render the view with validation errors.
3. Invoke the feature service's write method.
4. Let domain exceptions propagate to the global exception middleware (§10), or, for expected workflow state mismatches, redirect to the detail view with a status message (see §4.3).
5. On success, redirect to a confirmation or details view (Post/Redirect/Get).

### 4.3 Workflow State Mismatches

When an action's precondition fails because the **current submittal (or other resource) status does not allow the operation** — e.g., acknowledging an already-closed submittal, submitting a revision that has no `ReviseAndResubmit` decision — the controller **redirects** to the resource's detail view with a `TempData["Error"]` message rather than letting the request 403 or 500.

This is distinct from **authorization failures** (user is not permitted to perform the operation at all) which surface as 403 via the global exception flow. The distinction:

| Scenario | Response |
|---|---|
| User is not permitted to perform the operation (wrong role, not assigned reviewer) | 403 via global exception middleware |
| Operation is valid in principle but the resource is in the wrong status right now | Redirect to detail view with a status message |

The rationale: the first is an access violation, the second is normal workflow state. Showing a 403 for a legitimate user trying a legitimate action on the wrong status is user-hostile.

### 4.4 Data Scoping vs. Authorization

- **Data scoping** — limiting what a query returns based on the caller's identity (e.g., "list only submittals in projects the caller is a member of"). This is a Web-layer concern for list views, dropdowns, and detail-view access.
- **Authorization** — determining whether a caller may perform a specific operation. This is enforced by `[Authorize(Policy)]` attributes and Application-layer checks.

Both are required. Neither replaces the other. A workflow controller that hides an assign-reviewer button from a non-PM is performing data scoping; the assign-reviewer endpoint must still reject the non-PM at the policy level even if they construct the request manually.

### 4.5 Conventions

| # | Convention |
|:---:|---|
| CI-01 | Controllers do not catch Application-service exceptions unless they need to render a specific view for the exception. Otherwise, exceptions propagate to the global exception middleware (§10). |
| CI-02 | Redirects after successful writes use Post/Redirect/Get to prevent double-submission. |
| CI-03 | Route parameters identify resources; form parameters carry the payload. |
| CI-04 | Workflow state mismatches redirect to the detail view with a `TempData["Error"]` message (§4.3). Authorization failures propagate to the exception flow (§10). |
| CI-05 | Controllers inject both the **write feature service** and the **query service** for their feature. Write operations go through the feature service; reads go through the query service (ADR-0004 amended). |
| CI-06 | Controllers may inject cross-feature query services (e.g., a submittals controller injecting `IProjectQueryService` to populate a project dropdown). They do not inject cross-feature write services — cross-module writes go through the owning module's service via the Application layer, not directly from a workflow controller. |

---

## 5. View Model Design Conventions

| # | Convention |
|:---:|---|
| VM2-01 | View models are plain classes with public properties. No behavior beyond computed convenience properties. |
| VM2-02 | Input view models use DataAnnotations attributes for format validation. |
| VM2-03 | Output view models carry display-formatted data (formatted dates, computed badge classes, display labels). |
| VM2-04 | View models are public in the Web project. Never shared with Application. |
| VM2-05 | View models are organized **within workflow slices** — `Features/{Feature}/{Workflow}/ViewModels/{Action}/`. The folder structure mirrors the workflow structure per Web Layer Architecture Design §3. |
| VM2-06 | View models follow the **three-tier sharing model** (Web Layer Architecture Design §4). A view model used by only one workflow stays in that workflow's `ViewModels/`. A view model used by 2+ workflows promotes to `Features/{Feature}/_Shared/ViewModels/`. A view model used by 2+ features promotes to the global shared tier. |
| VM2-07 | Before promoting a view model to `_Shared/`, ask "should this be an Application DTO?" per Web Layer Architecture Design §5. Most shared view models are Application projections in disguise and belong in the Application layer, not in `_Shared/`. |

---

## 6. DTO-to-View-Model Mapping

| # | Convention |
|:---:|---|
| MP-01 | Mapping from DTO to view model happens in the controller (or a static factory method on the view model). No mapping library. |
| MP-02 | No AutoMapper or other reflection-based mapper. |
| MP-03 | Factories are static methods on the view model (e.g., `public static SubmittalDetailsViewModel From(SubmittalDetailsDto dto)`). |
| MP-04 | Factories perform display shaping (formatting, status labels) but not business logic. |
| MP-05 | Common formatting logic (enum → display string, status → badge class) belongs in **shared formatters** in the global shared tier, not duplicated across view model factories. For example, a `RoleLabelFormatter` in `Shared/ViewModels/` centralizes role display labels; `StatusBadgeViewModel.From(status)` centralizes status-to-badge mapping. |
| MP-06 | When formatting diverges between features (e.g., different presentation of the same enum), the divergence is a signal that the shared formatter should be split — not that local formatting should be reintroduced. |

---

## 7. Razor Layout, Partials, and Sharing

### 7.1 Structure (per Web Layer Architecture Design)

Views live within the workflow slice that owns them:

```text
Features/{Feature}/{Workflow}/Views/{Action}/View.cshtml   ← entry view
Features/{Feature}/{Workflow}/Views/{Action}/_*.cshtml     ← partial specific to this action
Features/{Feature}/{Workflow}/Views/_*.cshtml              ← partial shared within the workflow
Features/{Feature}/_Shared/_*.cshtml                       ← partial shared within the feature
Shared/Views/_*.cshtml                                     ← partial shared across all features
```

### 7.2 Entry View Naming

Entry views are named **`View.cshtml`**, not `Index.cshtml`. This avoids the `Index/Index.cshtml` collision and disambiguates when every action folder has a view file with the same name (Web Layer Architecture Design §3.2).

### 7.3 Layout

| # | Convention |
|:---:|---|
| RZ-01 | One `Shared/Views/_Layout.cshtml` provides the common chrome (navigation, footer, common scripts). |
| RZ-02 | Role-based navigation is resolved by the layout via a role switch that selects one of `Navigation/{Role}/_Navigation.cshtml`. The layout does not define nav items — the presence of an item in a role navigation partial **is** the role rule for that item. |
| RZ-03 | The layout fails closed — an unrecognized or missing role renders an empty navigation. No default nav, no fallback menu. |

### 7.4 Partial Views

| # | Convention |
|:---:|---|
| RZ-04 | Shared partials live at the tier determined by the three-tier promotion rule (Web Layer Architecture Design §4.2). |
| RZ-05 | Partials receive strongly-typed models, not view-data dictionaries. |
| RZ-06 | Partials are prefixed with `_` to distinguish fragments from entry views. |
| RZ-07 | Partials are never nested more than one level deep — `_RevisionCard.cshtml` should not itself include `_DocumentRow.cshtml` which includes `_ButtonInline.cshtml`. Two levels is the limit; three means the decomposition model is wrong. |
| RZ-08 | A partial is created only when it earns one of three justifications: (a) **reuse** across 2+ views, (b) **independent modification** (changes for reasons the surrounding view doesn't), or (c) **cognitive load** (substantial enough to reason about in isolation). A three-line partial used once does not earn the name. |
| RZ-09 | Partials do not receive their own view models. They receive a slice of the parent view's model (e.g., a single `SubmittalRevisionItemViewModel`), not a `_RevisionCardViewModel`. If a partial needs data the parent doesn't carry, that's a signal the parent model is missing data or the concern is a View Component (see §7.5). |

### 7.5 Partial vs. View Component

| Tool | When to use |
|---|---|
| **Partial** | Data comes from the parent view's model. Pure rendering. Most fragments in this codebase. |
| **View Component** | The fragment needs its own DI-injected service, async query, or has a data source independent of the parent. Rare — introduce only when a partial cannot serve the need. |

Current shared partials (`_StatusBadge`, `_Pager`, `_Breadcrumbs`, `_FlashMessages`) are all Partials — they receive their data from the parent.

### 7.6 Client-Side Validation

| # | Convention |
|:---:|---|
| RZ-10 | Client-side validation is enabled via the standard unobtrusive validation pipeline (jQuery Validation + Unobtrusive Validation). |
| RZ-11 | Client-side validation is convenience only — server-side validation in the Application layer is authoritative. |

---

## 8. Anti-Forgery Token Handling

| # | Convention |
|:---:|---|
| AF-01 | All forms use `<form asp-action="..." asp-controller="...">` which automatically generates the anti-forgery token. |
| AF-02 | The `[AutoValidateAntiforgeryToken]` attribute is applied globally (via MVC filters in the composition root) to validate tokens on state-changing HTTP verbs. |
| AF-03 | AJAX requests that mutate state include the anti-forgery token via a request header (`RequestVerificationToken`). |
| AF-04 | Generation alone is insufficient — validation is enforced. |

---

## 9. Client-Side Asset Strategy

| # | Convention |
|:---:|---|
| CA-01 | Bootstrap 5 is provided via the standard ASP.NET Core template's `wwwroot/lib/` folder. |
| CA-02 | jQuery is included for Bootstrap plugin compatibility and for unobtrusive validation. |
| CA-03 | No SPA framework, no TypeScript, no npm build step. |
| CA-04 | Custom JavaScript is minimal, vanilla, and lives in `wwwroot/js/`. |
| CA-05 | Static assets use version query strings (`?v=1.0.0`) for cache busting. |

---

## 10. Error Page Design and Error Flow

### 10.1 Error Flow

Errors are handled by a single global exception middleware registered **first** in the pipeline (Application Design §4.2.5). The middleware:

1. Catches all unhandled exceptions.
2. Maps the exception type to an HTTP status code per Application Design §4.2.4 (domain exceptions → 400, not-found → 404, authorization → 403, concurrency/conflict → 409, unhandled → 500).
3. Logs the exception at `Error` or `Warning` (4xx) with correlation ID and full context.
4. Renders either an **error view** (for HTML requests) or a **ProblemDetails JSON response** (for JSON requests), based on content negotiation.
5. Re-executes the pipeline to the error action, which reads the exception context from `HttpContext.Items` and renders the view.

A secondary `StatusCodePagesWithReExecute` middleware routes **routing-level** 404s (no matching endpoint) to the same error dispatch action, distinguishing them by the `code` query-string parameter.

### 10.2 Error Views

| # | Convention |
|:---:|---|
| ER-01 | A single `Error.cshtml` view (in `Features/Home/Views/`) renders all unhandled exceptions in the pipeline. It displays the HTTP status, a reason phrase, and a "Return to dashboard" link. |
| ER-02 | In Development, `Error.cshtml` displays the exception message. In Production, it displays a generic message only. |
| ER-03 | `Error.cshtml` displays the **correlation ID** in a copyable format. Users reporting issues can provide the correlation ID; operators can trace the full log context for that request. |
| ER-04 | 403 responses (authorization failures) render a dedicated `AccessDenied.cshtml` view (in `Features/Account/Views/`) via the same error dispatch action. |
| ER-05 | 404 responses (both routing-level and resource-not-found) render a dedicated `NotFound.cshtml` view (in `Features/Home/Views/`) via the same error dispatch action. |
| ER-06 | A dedicated error dispatch action in `HomeController` handles both exception-originated errors and routing-originated status codes. The action sets the response status code and dispatches to the appropriate view based on the code. |
| ER-07 | In development, the developer exception page may be enabled **instead of** the production error view — but the global exception middleware still logs the exception. The two mechanisms are not mutually exclusive. |

### 10.3 Retry and Recovery UX

For concurrency conflicts (`ConcurrencyConflictException` → 409), the error page describes the conflict ("the record was modified by another user") and provides a link back to the affected resource. For other 5xx errors, the error page provides the correlation ID and a "Return to dashboard" action. No partial-state preservation — the user retries from the detail page.

---

## 11. Composition Root

The composition root lives in `SubmittalTracker.Web/Program.cs`. It is the only file in the entire solution that references all four layers. Its responsibilities are:

- Load configuration.
- Configure Serilog (before any service registration).
- Register each layer's services via that layer's extension method.
- Assemble the middleware pipeline.
- Run one-time startup tasks (identity seeding).
- Start the application.
- Ensure Serilog flushes on shutdown.

### 11.1 Service Registration Layout

The composition root delegates registration to layer-specific extension methods:

| Layer | Extension method | Owner of the method's content |
|---|---|---|
| Infrastructure — Logging | `AddInfrastructureLogging(this WebApplicationBuilder)` | Infrastructure Design (Serilog bootstrap) |
| Infrastructure (aggregate) | `AddInfrastructure(this IServiceCollection, IConfiguration)` | Infrastructure Design (delegates to Persistence, Identity, Cookie Auth, File Storage, IClock) |
| Application | `AddApplication(this IServiceCollection, IConfiguration)` | Application Design |
| Web | `AddWebServices(this IServiceCollection)` | Presentation Design (this document) — MVC, authorization policies, anti-forgery filter |

**Conventions:**

| # | Convention |
|:---:|---|
| PS3-01 | `AddInfrastructureLogging` is invoked **first**, before any other registration, so startup logs (DI validation, seeding, migration detection) flow through Serilog. |
| PS3-02 | `AddInfrastructure` is the **aggregate** extension — it internally calls each Infrastructure concern's extension method (Persistence, Identity, Cookie Auth, File Storage, Clock). The composition root does not invoke individual Infrastructure concerns. |
| PS3-03 | `AddApplication` registers feature services and query services. |
| PS3-04 | `AddWebServices` registers MVC controllers and views, authorization policies, and the global anti-forgery filter. |
| PS3-05 | No layer's extension method is invoked by another layer. Only the composition root invokes them. |

### 11.2 `Program.cs` Structure

The composition root's `Program.cs` follows this sequence:

1. **Create the builder** — `WebApplication.CreateBuilder(args)`.
2. **Configure Serilog** — `builder.AddInfrastructureLogging()` (must run before any other registration).
3. **Register services** — `AddInfrastructure(builder.Configuration)`, `AddApplication(builder.Configuration)`, `AddWebServices()`.
4. **Build the application** — `builder.Build()`.
5. **Configure the middleware pipeline** — `app.UseWebPipeline()` (see §11.3).
6. **Run startup tasks** — resolve `IdentitySeeder` in a scope and seed the initial admin (§11.4).
7. **Start the application** — `app.Run()`.
8. **Flush Serilog on shutdown** — `finally { await Log.CloseAndFlushAsync(); }`.

**Conventions:**

| # | Convention |
|:---:|---|
| PS3-06 | The sequence above is fixed. Steps are not reordered without revisiting this document. |
| PS3-07 | Configuration and logging are established before any service registration — the extension methods may read configuration, and early startup logs must be captured. |
| PS3-08 | The middleware pipeline is configured after the application is built, before startup tasks run. |
| PS3-09 | The startup try/catch wraps `app.Run()` and `finally` flushes Serilog. Fatal exceptions during startup are logged at `Critical` before the exception propagates. |

### 11.3 Middleware Pipeline Composition

The middleware pipeline is assembled in `UseWebPipeline()`. The order is **specific and intentional**:

| Order | Middleware | Purpose |
|:---:|---|---|
| 1 | **Correlation ID middleware** | Assigns a correlation ID to every request; echoes it in the response header; pushes it onto `LogContext` so all downstream logs carry it. |
| 2 | **Global exception middleware** | Catches all unhandled exceptions; maps to status codes; logs with correlation ID; renders error page or ProblemDetails. |
| 3 | **Serilog request logging** | Emits one completion log per request, enriched with correlation ID (from position 1), user ID (from position 9 via `IDiagnosticContext`), and request metadata. |
| 4 | **HTTPS redirection** | Redirects HTTP → HTTPS. |
| 5 | **Static files** | Serves static assets (`wwwroot/`). Runs before routing to short-circuit asset requests. |
| 6 | **Routing** | Matches requests to endpoints. |
| 7 | **Status code pages** | Routes routing-level 404s (no matching endpoint) to the error dispatch action via `UseStatusCodePagesWithReExecute`. |
| 8 | **Authentication** | Populates `HttpContext.User` from the cookie. |
| 9 | **User context enrichment** | Pushes the authenticated user ID onto `LogContext` and `IDiagnosticContext` (after authentication, before authorization). |
| 10 | **Authorization** | Enforces `[Authorize]` policies. |
| 11 | **Endpoints (MVC routing)** | Dispatches to the matched controller action. |

**Conventions:**

| # | Convention |
|:---:|---|
| MWP-01 | Correlation ID is **first** — all downstream middleware and logs must carry it. |
| MWP-02 | Global exception handling is **second** — must catch all exceptions from downstream middleware, including those from position 3+. |
| MWP-03 | Serilog request logging is **third** — must run after correlation (so its logs carry correlation ID) and before authentication (so its wrapper encloses the auth flow). |
| MWP-04 | Authentication is **before** authorization — authorization depends on the authenticated user. |
| MWP-05 | User context enrichment is **between** authentication and authorization — it needs an authenticated user, and its output is used by authorization and downstream logging. |
| MWP-06 | Static files are served **before** routing — avoids routing overhead on asset requests. |
| MWP-07 | Status code pages is **after** routing and **before** endpoints — it needs routing to have failed (to detect a 404) but must run before endpoint dispatch can suppress the status code. |
| MWP-08 | The pipeline does not vary by feature or role — all requests flow through the same pipeline. |
| MWP-09 | The composition of the pipeline is owned by this document; the behavior of each middleware piece is owned by the document that produces it (Correlation and Exception → this document; Serilog → Infrastructure Design; Authentication and Authorization → Security Design). |

### 11.4 Startup Tasks

| # | Convention |
|:---:|---|
| ST-01 | Identity seeding runs after `app.Build()` and pipeline configuration, but before `app.Run()` — in a `using` scope, awaiting the seeder. |
| ST-02 | Seeding is idempotent — it no-ops if any user already exists. On first deploy, it creates the initial System Administrator from configuration. |
| ST-03 | Seed credentials are supplied via configuration (`Identity:Seed:*`). Missing seed config is a legitimate operational state (deferred admin provisioning) — the seeder logs a warning and continues. |
| ST-04 | Database migrations are **not** applied at startup. They are an explicit deployment step (Infrastructure Design §10.9). This is deliberate: applying migrations on startup couples schema changes to application restarts and violates the deployment boundary. |
| ST-05 | Configuration validation and health-check registration are **pending implementation** — see §11.5 and §11.6. |

### 11.5 Startup Fail-Fast Validation (Pending)

The following conventions are established but **not yet implemented** in the current code. They are the specification for the eventual startup validation layer.

| # | Convention |
|:---:|---|
| SF-01 | Configuration validation runs at startup. If invalid, the application does not start. |
| SF-02 | Database connectivity is verified at startup via a simple query. If unreachable, the application does not start (unless explicitly configured to defer — not the default). |
| SF-03 | Pending migrations are detected at startup. If any are pending, the application logs a `Critical` error. In production, it refuses to start (to prevent running an application against an unmigrated schema). |
| SF-04 | Required configuration sections are validated to be present and well-formed. Sections are contributed by each layer: persistence keys (Infrastructure Design), identity keys (Security Design), file storage keys (File Storage Design), logging keys (Application Design). |
| SF-05 | Fail-fast errors are logged at `Critical` level with remediation hints. |
| SF-06 | Validation runs after the pipeline is configured and before the application begins accepting requests. |

### 11.6 Health Check Registration (Pending)

The following conventions are established but **not yet implemented**. They are the specification for the eventual health-check endpoint.

| # | Convention |
|:---:|---|
| HC-01 | The composition root registers a `/health` endpoint via ASP.NET Core Health Checks middleware. |
| HC-02 | The endpoint returns HTTP 200 when all registered checks pass, HTTP 503 when any check fails. |
| HC-03 | The endpoint is not authenticated — accessible to load balancers and monitoring systems. |
| HC-04 | The endpoint does not leak configuration details — only pass/fail per check. |
| HC-05 | The checks themselves are contributed by the layers that own the concern: database connectivity check (Infrastructure Design), file storage availability check (File Storage Design). Presentation Design contributes only the endpoint registration and the response shaping. |
| HC-06 | Health check registration occurs after the pipeline is configured and before the application starts serving traffic. |

---

## 12. Relationship to Other Documents

| Document | Relationship |
|---|---|
| **Web Layer Architecture Design v1.0** | Defines the workflow-based folder structure, the three-tier sharing model, and the workflow slicing rules that this document operates within. Where the two overlap, Web Layer Architecture Design wins on structure; this document wins on conventions within that structure. |
| **Application Design v1.3** | Defines the query services and feature services that controllers invoke. Amended ADR-0004 (writes-only feature services, separate query services) is reflected in this document's §4.5 CI-05. |
| **Infrastructure Design v1.1** | Owns the Serilog bootstrap and persistence registrations that the composition root invokes. |
| **Security Design** | Owns the cookie authentication configuration, authorization policies, and anti-forgery behavior that the composition root registers and controllers apply. |
| **File Storage Design v2.0** | Owns the file storage contract that controllers use for document upload/download workflows. |
| **Technical Design** | Owns the specific routing attribute syntax, view-location mechanism implementation, DI registration details, and framework-specific code. |

---

*End of Presentation Design v1.1.*
