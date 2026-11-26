# Presentation Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Presentation Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.1, Data Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 6 of 8 |

---

## 1. What Is Presentation Design?

The Presentation layer is the HTTP surface. It receives requests, binds them to typed inputs, invokes Application services, maps results to view models, and renders Razor views. It also owns the composition root — the single `Program.cs` entry point where every layer's services are wired into the DI container and the middleware pipeline is assembled.

### What Presentation Design covers

- Controller design conventions.
- Controller-to-service interaction patterns.
- View model design and DTO-to-view-model mapping.
- Razor layout, partial, and anti-forgery conventions.
- Client-side asset strategy.
- Error page design.
- The composition root — service registration, `Program.cs` structure, middleware pipeline order, startup fail-fast validation, and health check endpoint registration.

### What Presentation Design does not cover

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
| §3 Controller Design Conventions | Architecture Design §3.2 (Presentation responsibilities), §9 (MVC) |
| §4 Controller-to-Service Interaction | Architecture Design §3.6 (layer interaction) |
| §5 View Model Design | Architecture Design §9 |
| §6 DTO-to-View-Model Mapping | Architecture Design §9 |
| §7 Razor Layout Conventions | Architecture Design §9 |
| §8 Anti-Forgery Token Handling | Architecture Design §6.7 (security boundaries), §14.5 (security) |
| §9 Client-Side Asset Strategy | Architecture Design §9 |
| §10 Error Page Design | Application Design §4.2 (exception taxonomy and HTTP mapping) |
| §11 Composition Root | Architecture Design §4.2 (composition root responsibilities) |
| §11.3 Middleware Pipeline | Architecture Design §14.4 |
| §11.4 Startup Fail-Fast | Architecture Design §14.5 |
| §11.5 Health Check Registration | Architecture Design §14.4 |

### 2.2 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | Presentation depends on Application and on Infrastructure at the composition root only. No controller or view references Infrastructure types. | Architecture Design §3.7.4 |
| C-02 | Controllers are thin. They bind, invoke, map, return. No business logic, no persistence access. | Architecture Design §9.2 |
| C-03 | Controllers never access the `DbContext`, repositories, or query contracts. All reads and writes go through Application services. | Architecture Design §9.2 |
| C-04 | Cookie-based authentication. Not JWT, not token-based. | Architecture Design §6.1 |
| C-05 | CSRF protection is mandatory. Anti-forgery token generation and validation on all state-changing requests. | Architecture Design §14.5 |
| C-06 | Server-rendered Razor views. No SPA framework, no client-side router. | Architecture Design §9.5 |
| C-07 | HTTPS enforced. HTTP requests to state-changing endpoints redirect to HTTPS. | Architecture Design §14.5 |

---

## 3. Controller Design Conventions

| # | Convention |
|:---:|---|
| CO-01 | Controllers are thin — bind the request, invoke an Application service, map the result to a view model, return the view. |
| CO-02 | Controllers use attribute routing (e.g., `[Route("projects/{projectId}/submittals")]`). |
| CO-03 | Controllers declare `[Authorize(Policy = "...")]` on every action or at the class level. |
| CO-04 | Controllers never access persistence directly. They never inject the `DbContext`, repositories, or query contracts. |
| CO-05 | Controllers do not contain business logic — validation, orchestration, and rule enforcement all live in Application and Domain. |
| CO-06 | Controllers log at `Information` level on successful operations where user action is significant (login, submittal submission), `Warning` on authorization failures. |
| CO-07 | Controllers use `ProblemDetails` (RFC 7807) or plain status codes depending on the endpoint's purpose. API-style endpoints use `ProblemDetails`; HTML-rendering endpoints return error views. |

---

## 4. Controller-to-Service Interaction Pattern

Every controller action follows one of these patterns:

**Read pattern:**

1. Bind inputs from the request.
2. Invoke the Application service query method.
3. Map the DTO to a view model.
4. Return the view.

**Write pattern:**

1. Bind inputs from the form.
2. If model state is invalid, re-render the view with validation errors.
3. Invoke the Application service command method.
4. If the service throws a domain exception, let the global exception handler map it (or, for expected user-facing validation, catch and re-render with the error).
5. On success, redirect to a confirmation or details view.

**Conventions:**

| # | Convention |
|:---:|---|
| CI-01 | Controllers do not catch exceptions from Application services unless they need to render a specific view for the exception. Otherwise, exceptions propagate to the global exception handler. |
| CI-02 | Redirects after successful writes use Post/Redirect/Get to prevent double-submission. |
| CI-03 | Route parameters identify resources; form parameters carry the payload. |

---

## 5. View Model Design Conventions

| # | Convention |
|:---:|---|
| VM2-01 | View models are plain classes with public properties. No behavior beyond computed convenience properties. |
| VM2-02 | Input view models use DataAnnotations attributes for format validation. |
| VM2-03 | Output view models carry display-formatted data (e.g., formatted dates, computed badge classes). |
| VM2-04 | View models are public in the Web project. Never shared with Application. |
| VM2-05 | View models are organized in `ViewModels/<Module>/` folders. |

---

## 6. DTO-to-View-Model Mapping

| # | Convention |
|:---:|---|
| MP-01 | Mapping from DTO to view model happens in the controller (or a static mapper method in the view model's file). |
| MP-02 | No AutoMapper or other mapping library. |
| MP-03 | Mappers are static factory methods on the view model (e.g., `public static SubmittalDetailsViewModel FromDto(SubmittalDetailsDto dto)`). |
| MP-04 | Mappers perform display shaping (formatting, status labels) but not business logic. |

---

## 7. Razor Layout and Partial Conventions

| # | Convention |
|:---:|---|
| RZ-01 | One `_Layout.cshtml` provides the common chrome (navigation, footer, common scripts). |
| RZ-02 | Shared partials live in `Views/Shared/` (`_ValidationScriptsPartial`, `_PaginationPartial`, `_StatusBadgePartial`). |
| RZ-03 | Module-specific views live in `Views/<Module>/`. |
| RZ-04 | Partials receive strongly-typed models, not view-data dictionaries. |
| RZ-05 | Client-side validation is enabled via the standard unobtrusive validation pipeline (jQuery Validation + Unobtrusive Validation). |

---

## 8. Anti-Forgery Token Handling

| # | Convention |
|:---:|---|
| AF-01 | All forms use `<form asp-action="..." asp-controller="...">` which automatically generates the anti-forgery token. |
| AF-02 | The `[AutoValidateAntiforgeryToken]` attribute is applied globally (in `Program.cs` via MVC filters) to validate tokens on `POST`, `PUT`, `DELETE` requests. |
| AF-03 | AJAX requests that mutate state include the anti-forgery token via a request header (`RequestVerificationToken`). |
| AF-04 | Validation is enforced — generation alone is insufficient. |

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

## 10. Error Page Design

| # | Convention |
|:---:|---|
| ER-01 | A single `Error.cshtml` view handles all error responses in production. |
| ER-02 | The view displays a user-friendly message, the request identifier, and a link to the home page. |
| ER-03 | In development, the developer exception page is enabled (stack traces visible). |
| ER-04 | Authorization errors surface via a dedicated `AccessDenied.cshtml` view. |
| ER-05 | Not-found errors surface via a dedicated `NotFound.cshtml` view. |

---

## 11. Composition Root

The composition root lives in `SubmittalTracker.Web/Program.cs`. It is the only file in the entire solution that references all four layers. Its responsibilities are:

- Load configuration.
- Configure logging.
- Register each layer's services via that layer's extension method.
- Assemble the middleware pipeline.
- Validate configuration and dependencies at startup.
- Register the health check endpoint.

### 11.1 Service Registration Layout

The composition root delegates registration to layer-specific extension methods:

| Layer | Extension method | Owner of the method's content |
|---|---|---|
| Application | `AddApplication(this IServiceCollection)` | Application Design |
| Infrastructure — Persistence | `AddPersistence(this IServiceCollection, IConfiguration)` | Infrastructure Design |
| Infrastructure — Identity | `AddIdentityServices(this IServiceCollection, IConfiguration)` | Security Design |
| Infrastructure — File Storage | `AddFileStorage(this IServiceCollection, IConfiguration)` | File Storage Design |

**Conventions:**

| # | Convention |
|:---:|---|
| PS3-01 | Each layer exposes its own registration extension method. The composition root invokes them in the order shown above. |
| PS3-02 | The composition root does not register individual services directly — it delegates entirely to the layer extension methods, except for MVC, authorization, and middleware registration which are Presentation concerns. |
| PS3-03 | The composition root may additionally invoke an aggregate `AddInfrastructure(...)` extension that internally calls the three Infrastructure-layer extension methods (Persistence, Identity, File Storage) in order. Whether to use the aggregate or individual extensions is a Presentation Design choice. |
| PS3-04 | No layer's extension method is invoked by another layer. Only the composition root invokes them. |

### 11.2 Program.cs Structure

The composition root's `Program.cs` follows this sequence:

1. **Configuration loading** — build the configuration source (environment variables, secret storage, `appsettings.{Environment}.json`, `appsettings.json`).
2. **Logging setup** — configure log levels and sinks (per Application Design §4.4).
3. **Service registration** — invoke each layer's extension method; register MVC controllers and views; register authorization policies; register anti-forgery filter.
4. **Build the application** — build the `WebApplication` instance.
5. **Middleware pipeline** — configure the pipeline order (§11.3).
6. **Startup validation** — run fail-fast validation (§11.4).
7. **Health check registration** — register the `/health` endpoint (§11.5).
8. **Start the application** — `app.Run()`.

**Conventions:**

| # | Convention |
|:---:|---|
| PS3-05 | The sequence above is fixed. Steps are not reordered without revisiting this document. |
| PS3-06 | Configuration and logging are established before any service registration — the extension methods may read configuration. |
| PS3-07 | Middleware pipeline assembly occurs after the application is built and before startup validation — validation needs the pipeline to be constructed to verify its own dependencies. |

### 11.3 Middleware Pipeline Composition

The middleware pipeline is registered in this order:

| Order | Middleware | Owner of the middleware's behavior |
|:---:|---|---|
| 1 | Exception handler (or developer exception page in development) | Application Design §4.2.5 (the handler itself) |
| 2 | HSTS (production only) | Security Design |
| 3 | HTTPS redirection (production only) | Security Design |
| 4 | Static files | Presentation Design (this document) |
| 5 | Routing | Presentation Design (this document) |
| 6 | Authentication | Security Design |
| 7 | Authorization | Security Design |
| 8 | Endpoints (MVC routing) | Presentation Design (this document) |

**Conventions:**

| # | Convention |
|:---:|---|
| MWP-01 | Exception handling middleware is first — all downstream failures are caught and mapped. |
| MWP-02 | Authentication is before authorization — authorization depends on the authenticated user. |
| MWP-03 | Static files are served before routing to avoid routing overhead on asset requests. |
| MWP-04 | The pipeline does not vary by module — all requests flow through the same pipeline. |
| MWP-05 | The composition of the pipeline is owned by this document (Presentation Design); the design of each middleware piece is owned by the document that produces it. |
| MWP-06 | The middleware pipeline is registered in `Program.cs` after the application is built and before startup validation. |

### 11.4 Startup Fail-Fast Validation

| # | Convention |
|:---:|---|
| SF-01 | Configuration validation runs at startup. If invalid, the application does not start. |
| SF-02 | Database connectivity is verified at startup via a simple query. If unreachable, the application does not start (unless explicitly configured to defer — not the default). |
| SF-03 | Pending migrations are detected at startup. If any are pending, the application logs a `Critical` error and (in production) refuses to start. |
| SF-04 | Required configuration sections are validated to be present and well-formed. Sections contributed by each layer: persistence keys (Infrastructure Design), identity keys (Security Design), file storage keys (File Storage Design), logging keys and reminder keys (Application Design). |
| SF-05 | Fail-fast errors are logged at `Critical` level with remediation hints. |
| SF-06 | Validation runs after the middleware pipeline is assembled and before the application begins accepting requests. |

### 11.5 Health Check Registration

| # | Convention |
|:---:|---|
| HC-01 | The composition root registers a `/health` endpoint via ASP.NET Core Health Checks middleware. |
| HC-02 | The endpoint returns HTTP 200 when all registered checks pass, HTTP 503 when any check fails. |
| HC-03 | The endpoint is not authenticated — accessible to load balancers and monitoring systems. |
| HC-04 | The endpoint does not leak configuration details — only pass/fail per check. |
| HC-05 | The checks themselves are contributed by the layers that own the concern: database connectivity check (Infrastructure Design), file storage availability check (File Storage Design). Presentation Design contributes only the endpoint registration and the response shaping. |
| HC-06 | Health check registration occurs after the middleware pipeline is assembled and before the application starts serving traffic. |

---

*End of Presentation Design.*
