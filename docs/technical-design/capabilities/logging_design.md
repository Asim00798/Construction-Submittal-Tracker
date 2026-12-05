# Logging Design

*Logging — Technical Design*

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Logging Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.2, Data Model v1.2, TRD v1.3, ADR-0004 (amended 2026-12-01), ADR-0008, ADR-0015 |
| **Position in Document Set** | Document 9 of 9 |

---

## 1. What Is Logging Design?

Logging Design specifies the end-to-end design of the logging capability — how structured log events are produced across every layer, how they are correlated to requests and users, how they are written to sinks, and how operational and security concerns are addressed.

It is a **capability document** (Technical Design Overview §3.1): it slices through all four layers. Middleware runs in the Presentation layer, Application services produce business-event logs directly, Infrastructure provides the Serilog bootstrap and the EF Core command interceptor, and configuration lives in the Web layer's `appsettings.json`.

### What Logging Design Does Not Cover

- **Metrics and tracing** — no OpenTelemetry, no distributed tracing, no metrics pipeline in v1. Logging is the sole observability signal.
- **Audit history** — audit records (`StatusTransition`, `ReturnByOverride`, `ReviewReassignment`) are business data persisted to SQL Server, not log events. They are owned by the Domain Model, not by this capability. See ADR-0011.
- **Background jobs** — ADR-0008 excludes asynchronous workloads; there are no hosted services, no message consumers, no scheduled jobs to correlate.
- **External log aggregation** — the sinks configured in v1 are Console and rolling File. Sending to a centralized platform (Splunk, Datadog, Application Insights) is a deployment concern deferred to Phase 13.

Where Logging Design references a contract or type from another layer (e.g., `ICurrentUserService`, `ContextKeys`), that item is owned by its respective document and referenced here.

---

## 2. Traceability and Constraints

### 2.1 Traceability

| Section | Derived from |
|---|---|
| §3 Architecture | Architecture Design §7.1, §14.4 |
| §4 Components | ADR-0011 (audit vs. logging), ADR-0004 amended (no MediatR pipeline) |
| §5 Data Flow | ADR-0015 (server-rendered MVC), TRD TR-NFR-006 |
| §6 Configuration | TRD TR-OR-004, TR-OR-005, TR-OR-006 |
| §7 Sensitive Data | TRD TR-SR-011, TRD §5.3 |
| §8 Middleware Ordering | TRD TR-NFR-010, Application Design §4.2.4 |
| §9 Operational Concerns | TRD TR-OR-004, TR-OR-006 |

### 2.2 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | No MediatR pipeline behaviors — feature services are called directly. | ADR-0004 (amended 2026-12-01) |
| C-02 | No background jobs, no message queues, no external log aggregator in v1. | ADR-0008 |
| C-03 | Server-rendered MVC — logging is scoped to the HTTP request lifecycle. | ADR-0015 |
| C-04 | Passwords, tokens, connection strings, and other secrets must never reach a sink. | TRD TR-OR-006, TR-SR-011 |
| C-05 | Exceptions thrown from Domain and Application must map to HTTP status codes in one place. | Application Design §4.2.4 (EH-01 to EH-05) |
| C-06 | Log files must live outside the web root and be protected by filesystem permissions. | TRD TR-OR-005, §5.2 |
| C-07 | Correlation IDs must be preserved across all log events within a single request. | TRD TR-OR-005 |
| C-08 | Application must operate with no external observability infrastructure. | ADR-0010 |

---

## 3. Architecture

The logging pipeline is HTTP-request-centric. Every log event produced while a request is in flight carries correlation and identity context established by middleware. No log event is produced outside a request lifecycle.

```mermaid
flowchart TD
    REQ(["HTTP request"]) --> CID["CorrelationIdMiddleware<br/>Establishes CorrelationId in Items and LogContext"]
    CID --> GEX["GlobalExceptionMiddleware<br/>Catches exceptions, logs at Warning or Error,<br/>renders error page or ProblemDetails JSON"]
    GEX --> SRL["UseSerilogRequestLogging<br/>HTTP completion log at Information<br/>method, path, status, duration, RequestHost, Scheme, RemoteIp"]
    SRL --> AUTH["UseAuthentication"]
    AUTH --> UCE["UserContextEnrichmentMiddleware<br/>Pushes UserId into LogContext and DiagnosticContext"]
    UCE --> AZ["UseAuthorization"]
    AZ --> EP["Endpoint<br/>Controller → Application service → Domain"]
    EP --> BIZ["ILogger.LogInformation<br/>Business events: created, submitted, decided"]
    EP --> SAVE["SubmittalTrackerDbContext.SaveChangesAsync"]
    SAVE --> LI["LoggingInterceptor<br/>SQL command text at Debug (dev only)"]
    BIZ --> SINKS
    LI --> SINKS[("Serilog sinks<br/>Console, rolling File")]
```

Three properties hold for every emitted event:

1. **Correlation** — every event carries the request's `CorrelationId` (either client-supplied via `X-Correlation-ID` or server-generated).
2. **Identity** — every event produced after `UseAuthentication` carries the authenticated `UserId`; pre-auth events carry no identity.
3. **Source context** — every event carries `SourceContext` (the emitting `ILogger<T>` category), making logs filterable by class.

---

## 4. Components

### 4.1 `ContextKeys` — Application/Shared/Constants

Cross-layer constants for logging-scope property names. Keeping them in Application means Presentation, Application, and Infrastructure all reference the same strings without circular dependencies.

```csharp
public static class ContextKeys
{
    public const string CorrelationId = "CorrelationId";
    public const string UserId = "UserId";
}
```

### 4.2 `CorrelationIdMiddleware` — Web/Middleware

**Layer:** Presentation.

**Responsibility:** Establish and propagate a per-request correlation ID.

**Behavior:**

- Reads `X-Correlation-ID` from the request header.
- Accepts it only if non-empty, ≤128 characters, and composed of alphanumeric / `-` / `_` / `.`. Anything else is rejected and replaced with a fresh GUID. Rejection prevents log injection via header values and prevents correlation collisions with malformed IDs.
- Stores the resolved value in `HttpContext.Items[ContextKeys.CorrelationId]`.
- Echoes it in the response header `X-Correlation-ID`.
- Pushes it onto the Serilog `LogContext` for the duration of `_next(context)`.

**Why the LogContext push matters:** every `ILogger<T>` call downstream — Application service business logs, `LoggingInterceptor` SQL, `SerilogRequestLogging` completion, `GlobalExceptionMiddleware` exception logs — automatically inherits `CorrelationId` without any additional plumbing.

### 4.3 `UserContextEnrichmentMiddleware` — Web/Middleware

**Layer:** Presentation.

**Responsibility:** Attach the authenticated user's ID to log events after authentication has run.

**Behavior:**

- Reads `ClaimTypes.NameIdentifier` from `HttpContext.User`; falls back to `"anonymous"` when no claim is present.
- Pushes to `LogContext` for the rest of the request (all downstream `ILogger<T>` events inherit it).
- Calls `IDiagnosticContext.Set(ContextKeys.UserId, ...)` so the value appears on the `UseSerilogRequestLogging` completion line.

**Why both:** `LogContext` covers events during the request; `IDiagnosticContext` covers the completion log emitted *after* the request handler finishes. Without the second call, the completion log has no `UserId`.

### 4.4 `GlobalExceptionMiddleware` — Web/Middleware

**Layer:** Presentation.

**Responsibility:** The sole place where exceptions are translated to HTTP status codes and logged at the appropriate level. Implements EH-01 through EH-05 from Application Design §4.2.5.

**Behavior:**

- Catches exceptions that escape `_next(context)`.
- Maps exception types to HTTP status codes (Domain → 400, NotFound → 404, Authorization → 403, Conflict/Concurrency → 409, all else → 500).
- Classifies log level: 4xx → Warning, 5xx → Error.
- Logs a structured event with `{StatusCode}`, `{ExceptionType}`, `{CorrelationId}`, `{Method}`, `{Path}`, and the exception object.
- Renders JSON `ProblemDetails` for API clients (`X-Requested-With: XMLHttpRequest` or `Accept: application/json`) or re-executes the pipeline to the HTML error page for browsers.
- Preserves `X-Correlation-ID` on the response header through `ResetResponse` — without this, the diagnostic link between response and log file is lost.
- Restores the mapped status code after pipeline re-execution, preventing an accidental 200 from MVC's default `View(...)` return.
- Guards against recursion via a sentinel `HttpContext.Items` key; recursive failures fall back to plain-text 500.

### 4.5 `LoggingExtensions` — Infrastructure/Logging

**Layer:** Infrastructure (composition).

**Responsibility:** Serilog bootstrap and request-completion middleware registration.

**`AddInfrastructureLogging(WebApplicationBuilder)`** — called from `Program.cs` before `AddInfrastructure(...)`:

- Configures `Log.Logger` from `appsettings.json` (via `ReadFrom.Configuration`).
- Applies global enrichers: `AppName`, `Environment`, `Version`, `MachineName`.
- Enables `Enrich.FromLogContext()` so `LogContext.PushProperty` values flow into events.
- Calls `builder.Host.UseSerilog()`.

**`UseInfrastructureLogging(WebApplication)`** — called from `Program.cs` after correlation middleware and before authentication:

- Registers `UseSerilogRequestLogging` with a custom message template: `"HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms"`.
- Adds `EnrichDiagnosticContext` values: `RequestHost`, `RequestScheme`, `RemoteIpAddress`.

### 4.6 `LoggingInterceptor` — Infrastructure/Persistence/Interceptors

**Layer:** Infrastructure.

**Responsibility:** Emit EF Core SQL command text at Debug level.

**Behavior:**

- Implements `DbCommandInterceptor.ReaderExecuting` and `ReaderExecutingAsync`.
- Logs `command.CommandText` only. **Parameter values are deliberately not logged** — they may contain business data.
- Guarded by `_logger.IsEnabled(LogLevel.Debug)` so the interceptor is effectively a no-op when Debug is disabled.

**Production behavior:** silent. The `appsettings.json` override for `SubmittalTracker.Infrastructure.Persistence.Interceptors` is set to `Warning`, ensuring the interceptor cannot accidentally log SQL in production even if a future change raises `Default` to Debug.

**Development behavior:** active. `appsettings.Development.json` overrides the interceptor namespace to `Debug`, enabling SQL visibility while `Microsoft.EntityFrameworkCore` stays at `Warning` — this is what suppresses EF Core's own verbose output and shows only the clean `LoggingInterceptor` trace.

### 4.7 What's Not in the Pipeline

| Component from typical Serilog setups | Omitted in Submittal Tracker | Reason |
|---|---|---|
| `LoggingBehavior` (MediatR) | Not present | ADR-0004 — no MediatR pipeline. Business-event logs are emitted directly from Application service methods. |
| `PerformanceBehavior` (MediatR) | Not present | `UseSerilogRequestLogging` captures request duration at the HTTP boundary; a per-handler stopwatch adds ceremony without new information at this scale. |
| `CorrelationScopeIntegrationEventHandler` | Not present | ADR-0008 — no background jobs, no async event handlers requiring correlation replay. |
| `IAppContext` / `ApplicationContext` | Removed during implementation | Injected `ICurrentUserService`, which injected `SubmittalTrackerDbContext`, which required interceptors — a circular dependency in the DI graph. The interceptor now reads `ClaimTypes.NameIdentifier` directly from `IHttpContextAccessor`. See §8.3. |

---

## 5. Data Flow

### 5.1 A Successful Request

```text
1. Client sends GET /Companies (with optional X-Correlation-ID header)
2. CorrelationIdMiddleware
      - resolves correlationId (header or new Guid)
      - stores in Items, sets response header
      - pushes to LogContext
3. GlobalExceptionMiddleware — installs try/catch wrapper (no exception → no-op)
4. UseSerilogRequestLogging — starts request timer
5. UseAuthentication — populates HttpContext.User from auth cookie
6. UserContextEnrichmentMiddleware
      - reads ClaimTypes.NameIdentifier
      - pushes UserId to LogContext + DiagnosticContext
7. Endpoint → CompaniesController.List → CompaniesService... (queries only; no writes)
8. Response rendered
9. UseSerilogRequestLogging — emits completion log:
      "HTTP GET /Companies responded 200 in 42.1031 ms"
      with CorrelationId, UserId, RequestHost, RequestScheme, RemoteIpAddress,
      AppName, Environment, Version, MachineName, SourceContext
```

### 5.2 A Failed Write Request (Domain Exception)

```text
1. Client sends POST /Companies/Create with invalid data
2. CorrelationIdMiddleware — resolves correlationId
3. GlobalExceptionMiddleware — installs try/catch
4. UseSerilogRequestLogging — starts timer
5. UseAuthentication — populates User
6. UserContextEnrichmentMiddleware — pushes UserId
7. Endpoint → CompaniesController.Create → CompaniesService.CreateCompanyAsync
8. Domain throws InvariantViolationException
9. GlobalExceptionMiddleware.HandleExceptionAsync
      - maps to 400
      - log level = Warning (4xx)
      - logs: "Unhandled exception for POST /Companies/Create
               (StatusCode=400, ExceptionType=...InvariantViolationException,
                CorrelationId=...)"
               with full exception object and stack trace
      - ResetResponse (restores X-Correlation-ID header)
      - WantsJson? — Accept header decision
      - HTML path → re-execute to /Home/Error → render Error.cshtml
                     restores 400 status after re-execution
10. UseSerilogRequestLogging — emits completion log with 400 status
```

Two log entries per failed request (exception + completion), both correlated, both with `UserId` and `{ExceptionType}`.

### 5.3 A Write With SQL Visibility (Dev Only)

```text
1. Client sends POST /Projects/Create
2. Middleware pipeline establishes correlation + user
3. Endpoint → ProjectsController.Create → ProjectsService.CreateProjectAsync
4. ProjectsService logs: "Project {ProjectId} ({Number}) created by {ActorUserId}"
   (Information level)
5. SubmittalTrackerDbContext.SaveChangesAsync fires
6. LoggingInterceptor.ReaderExecutingAsync
      - _logger.IsEnabled(Debug) == true (dev config)
      - logs: "EF SQL ({CommandId}): INSERT INTO [Projects] (...)"
      - no parameter values
7. Response returned
8. Completion log emitted
```

In **production**, step 6 becomes a no-op because `SubmittalTracker.Infrastructure.Persistence.Interceptors` is overridden to `Warning`. The interceptor's `IsEnabled` check fails, SQL is suppressed, business events continue at `Information`.

### 5.4 Enrichment Summary

Every log event carries, at minimum:

| Property | Source | Present on |
|---|---|---|
| `AppName` | Serilog enricher (`AddInfrastructureLogging`) | Every event |
| `Environment` | Serilog enricher | Every event |
| `Version` | Serilog enricher | Every event |
| `MachineName` | Serilog enricher | Every event |
| `SourceContext` | `ILogger<T>` automatic | Every event |
| `CorrelationId` | `CorrelationIdMiddleware` (LogContext) | All post-middleware events |
| `UserId` | `UserContextEnrichmentMiddleware` (LogContext + DiagnosticContext) | All post-auth events |
| `RequestHost`, `RequestScheme`, `RemoteIpAddress` | `UseInfrastructureLogging` (DiagnosticContext) | HTTP completion log |
| `StatusCode`, `ExceptionType` | `GlobalExceptionMiddleware` (explicit fields) | Exception log |

Correlation of the two event categories:

- Every event in a request shares `CorrelationId`.
- A failure produces both an exception log and a completion log, distinguishable by `ExceptionType` presence.

---

## 6. Configuration

### 6.1 `appsettings.json` (Production Defaults)

```json
{
  "App": {
    "Name": "SubmittalTracker.Web",
    "Version": "1.0.0"
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "System": "Warning",
        "SubmittalTracker.Infrastructure.Persistence.Interceptors": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] [{SourceContext}] {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/submittal-tracker-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 10485760,
          "rollOnFileSizeLimit": true,
          "shared": false,
          "flushToDiskInterval": "00:00:01",
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] [{CorrelationId}] [{SourceContext}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ],
    "Enrich": [ "FromLogContext" ]
  }
}
```

### 6.2 `appsettings.Development.json` (Development Overrides)

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Information",
        "Microsoft.AspNetCore": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "System": "Warning",
        "SubmittalTracker.Infrastructure.Persistence.Interceptors": "Debug"
      }
    }
  }
}
```

The dev override uses `Default: Debug` for full application visibility while keeping two noisy categories suppressed:

- `Microsoft.EntityFrameworkCore: Warning` — silences EF's own verbose output, leaving only `LoggingInterceptor`'s clean SQL trace visible.
- Everything framework-level stays at Warning.

### 6.3 Property Naming Convention

All custom structured properties use PascalCase: `AppName`, `Environment`, `Version`, `MachineName`, `CorrelationId`, `UserId`, `SourceContext`, `ExceptionType`, `StatusCode`, `ActorUserId`, `ProjectId`, `SubmittalId`, `CompanyId`, `FileId`, `FileName`, `Elapsed`.

This matches Serilog's default for message-template parameters (`{ProjectId}` → `ProjectId`). A log platform query like `SourceContext = "CompaniesService" AND ActorUserId = "..."` works because of this convention.

### 6.4 Sinks

| Sink | Purpose | Environment |
|---|---|---|
| **Console** | Container / IIS stdout. Captured by the process supervisor. | All |
| **Rolling File** | Persisted per-day log file, retained 30 days. | All |

No external sink. No SQL sink. No HTTP sink. ADR-0010 rules out integrations; ADR-0008 rules out message brokers.

### 6.5 Retention

`retainedFileCountLimit: 30` — 30 daily files retained. At 10 MB per file (with `rollOnFileSizeLimit: true`), worst case is 300 MB per retention window. For a single-tenant internal tool with modest request volume, actual size is typically < 5 MB/day.

30 days was chosen (rather than the 7 days seen in some defaults) because:

- Submittal workflows span weeks; correlating a report today with a request from 3 weeks ago is a legitimate diagnostic need.
- The audit trail lives in SQL Server (permanently); logs are diagnostic, not the source of truth. 30 days is a good balance between debuggability and disk footprint.

If a customer requires longer retention for compliance, a separate archival path (log-to-blob-on-rotation) is a Phase 13 concern.

---

## 7. Sensitive Data Handling

### 7.1 Excluded by Design

The following categories never enter a log message, structured property, or parameter:

| Category | Source | Defense |
|---|---|---|
| **Passwords** | Login, user provisioning | `CookieAuthenticationService.SignInAsync` logs `{Email}` but never `{Password}`. `UserProvisioningService.CreateUserAsync` logs `{UserId}`, `{Email}`, `{Role}` — never `{InitialPassword}`. |
| **Password hashes** | `AspNetUsers.PasswordHash` | Never read outside `UserManager`; never referenced in any log call. |
| **Connection strings** | `appsettings.json` | Not surfaced by any log event. Infrastructure layer never logs the connection string; `PersistenceExtensions` throws an `InvalidOperationException` naming the *missing* configuration key, not its value. |
| **Security stamps** | `AspNetUsers.SecurityStamp` | Never logged. `RotateSecurityStampAsync` logs `{UserId}` — the *fact* of rotation — not the stamp value. |
| **Authentication tokens** | Auth cookies | Never logged; HttpOnly cookies are not inspected in any middleware. |
| **File contents** | `StoredFile` bytes | `LocalFileStorageService` logs `{FileId}`, `{FileName}`, `{SizeBytes}` — metadata only. `LoggingInterceptor` skips parameter values, which for `FileId` insert includes the storage path (not sensitive) but not the bytes. |
| **Request bodies** | Any HTTP request | No middleware serializes `HttpContext.Request.Body`. |

### 7.2 Handled With Redaction

| Category | Behavior |
|---|---|
| **Email addresses** | Logged in plain text in three contexts: sign-in success (`User {UserId} ({Email}) signed in`), sign-in failure (`Sign-in failed for {Email}`), and `IdentitySeeder` provisioned admin (`initial System Administrator '{Email}' created`). Accepted: email addresses are legitimate business identifiers in an internal tool, and these specific events need to correlate to the actual user for operational diagnosis. |
| **Business entity names** | Company names, project names, submittal titles — logged with IDs, occasionally with names. Accepted: this is the business domain; the logs are inside the tenant's perimeter. |

### 7.3 Stack Traces

Stack traces are written **to sinks only** — never to a response body. `GlobalExceptionMiddleware.WriteProblemDetailsAsync` returns `ProblemDetails` with `Detail = ex.Message` for known exception types and `Detail = null` for unknown types. `ReExecuteToErrorPageAsync` publishes the exception via `HttpContext.Items`; the `HomeController.Error` action is expected to render `Status`, `CorrelationId`, and (in Development only) the exception — never stack traces in Production.

`appsettings.json` uses `{Exception}` in the output template — the sink captures `exception.ToString()` including the stack trace. This is correct: sinks are protected by filesystem permissions, users never see them.

### 7.4 What the Interceptor Does and Does Not Do

`LoggingInterceptor` captures `DbCommand.CommandText` — the parameterized SQL (`SELECT ... WHERE Id = @p0`). It does not capture `DbParameter.Value`. This means:

- **Visible:** query shape, table names, index hints, `SELECT` vs `INSERT` vs `UPDATE`.
- **Invisible:** actual parameter values (`@p0` might be a Guid, a search string, or a file size — no value reaches the sink).

This is a deliberate trade-off: shape is diagnostically useful (spotting N+1 or missing `WHERE`), values are not (they leak business data and inflate log size).

---

## 8. Middleware Ordering

### 8.1 Required Order

```text
1.  UseMiddleware<CorrelationIdMiddleware>()
2.  UseMiddleware<GlobalExceptionMiddleware>()
3.  UseInfrastructureLogging()              ← UseSerilogRequestLogging
4.  UseHttpsRedirection()
5.  UseStaticFiles()
6.  UseRouting()
7.  UseAuthentication()
8.  UseMiddleware<UserContextEnrichmentMiddleware>()
9.  UseAuthorization()
10. MapControllerRoute(...)
11. (Startup tasks: seed, health checks)
12. (Run)
13. finally { await Log.CloseAndFlushAsync(); }
```

### 8.2 Why Each Ordering Constraint Exists

| Constraint | If violated |
|---|---|
| **1 before 2** — Correlation must precede exception handling | Exceptions thrown *before* correlation is established log `CorrelationId=unknown`. Also `ResetResponse` has no correlation to restore. |
| **1 before 3** — Correlation must precede request logging | The Serilog completion log has no `CorrelationId`. The most-consulted log line in a file becomes uncorrelated. |
| **2 before 3** — Exception handling must precede request logging | Exceptions thrown by `UseSerilogRequestLogging` itself are uncaught (rare, but the failure mode is silent). |
| **7 before 8** — Auth must precede user enrichment | `HttpContext.User` has no claims when `UserContextEnrichmentMiddleware` runs → every `UserId` is `"anonymous"`. |
| **8 before 9** — User enrichment must precede authorization | Authorization logs produced by ASP.NET Core middleware would lack `UserId`. Currently no such logs exist, but the ordering leaves room for future policy handlers to log inside the correct scope. |
| **`Log.CloseAndFlushAsync` in `finally`** | Events buffered by the File sink (1-second flush interval) are lost on process termination. If the process crashes after a fatal exception, the exception and the preceding seconds of logs disappear. |

### 8.3 Circular Dependency Resolution (Implementation History)

An earlier design introduced `IAppContext` / `ApplicationContext` to abstract request-scoped identity for the audit interceptor. This failed at runtime:

```text
SubmittalTrackerDbContext construction
  → IInterceptor[] → BaseEntityAuditInterceptor
    → IAppContext → ApplicationContext
      → ICurrentUserService → SubmittalTrackerDbContext   ← cycle
```

The `IAppContext` abstraction was removed and `BaseEntityAuditInterceptor` reads `ClaimTypes.NameIdentifier` directly from `IHttpContextAccessor` (a singleton with no downstream dependencies). Logging does not participate in this cycle — no logging component injects `SubmittalTrackerDbContext`. The audit interceptor and the logging interceptor are siblings under the same interceptor registration; only the audit interceptor had the cycle risk.

---

## 9. Operational Concerns

### 9.1 Directory Layout

| Path | Purpose |
|---|---|
| `<publish-root>/logs/submittal-tracker-YYYYMMDD.log` | Rolling daily file. Created on first write; rotated at midnight or at 10 MB. |

The `logs/` directory is at the application's working directory by default. For IIS deployments, this is inside the site root but **must not** be under `wwwroot/`. For container deployments, mount a volume and set `Serilog:WriteTo[1]:Args:path` to an absolute path inside the volume.

### 9.2 File Protection

Log files are created with the process's default filesystem permissions. On Windows/IIS, this is typically `IIS_IUSRS` + Administrators. On Linux/containers, it is the process user.

- **Directory must not be publicly readable.** If the site root is web-accessible, `logs/` must be excluded from static file serving. In `Program.cs`, `UseStaticFiles()` serves `wwwroot/` only — `logs/` is outside that tree by default. Verify with a GET to `/logs/` in staging; it should return 404.
- **Directory must not be under `wwwroot/`.** This is a deployment-invariant, not a code-invariant. Document it in the deployment checklist.

### 9.3 Self-Diagnostics

Serilog's own error handling is silent by default. If the File sink cannot be opened (permission denied, disk full, path invalid), no log events are written — and no exception is raised.

For v1 this is acceptable (the app has other health signals). If operational visibility becomes important:

```csharp
Serilog.Debugging.SelfLog.Enable(msg => Console.Error.WriteLine(msg));
```

This writes Serilog's internal errors to stderr. Recommended for Phase 13, not required for v1.

### 9.4 What an Operator Can Do With the Logs

Given a support ticket with a correlation ID:

```bash
grep "CorrelationId: 7a3f..." logs/submittal-tracker-*.log
```

This returns:

- The `CorrelationId` line from `CorrelationIdMiddleware` (if it logged).
- The correlation-bearing completion log (`HTTP ... responded ... in ... ms`).
- Any exception log (`Unhandled exception for ... StatusCode=... ExceptionType=...`).
- Every business-event log emitted during the request (`Company {CompanyId} created by {ActorUserId}`).
- In development: the SQL commands executed.

Full reconstruction of what happened, from a single identifier.

Given an incident with no correlation ID (user says "it broke yesterday"):

```bash
grep "Unhandled exception" logs/submittal-tracker-20261204.log
```

Enumerate all exception logs for the day, filter by `ExceptionType`, cross-reference with `SourceContext` (which service) and `Path` (which endpoint). This is the operational triage path when correlation is not available.

---

## 10. Summary

Logging Design provides a complete observability capability scoped to the HTTP request lifecycle, matched to the Submittal Tracker's architectural decisions:

- **No MediatR pipeline** (ADR-0004) → business-event logging is emitted directly from Application services, not via a pipeline behavior.
- **No background jobs** (ADR-0008) → no correlation replay; every log event is attached to a live request.
- **No external integrations** (ADR-0010) → sinks are Console + File; centralized aggregation deferred to Phase 13.

The capability comprises:

- **Two middlewares** (`CorrelationIdMiddleware`, `UserContextEnrichmentMiddleware`) that establish correlation and identity context.
- **One exception middleware** (`GlobalExceptionMiddleware`) that maps exceptions to HTTP status codes and logs them at appropriate levels.
- **One EF Core interceptor** (`LoggingInterceptor`) that emits SQL at Debug, guarded by production configuration.
- **One Infrastructure extension** (`AddInfrastructureLogging` / `UseInfrastructureLogging`) that wires Serilog.
- **Two config files** (`appsettings.json`, `appsettings.Development.json`) that differ only in minimum level.

Every log event carries `AppName`, `Environment`, `Version`, `MachineName`, `SourceContext`. Every post-correlation event carries `CorrelationId`. Every post-authentication event carries `UserId`. Every failed request produces two correlated entries (exception + completion).

Sensitive data is excluded by design, not by redaction — no passwords, tokens, connection strings, or file contents reach any sink at any level. Stack traces are written to sinks only, never to HTTP responses.

The three behavioral properties the design must preserve under future evolution:

1. **Every log line is traceable to a request** — through `CorrelationId`.
2. **Every error produces a diagnostic pair** — exception log + completion log, both correlatable.
3. **No secret ever appears in a log** — verified by construction (no logging call references a secret) and by policy (Sensitive Data §7).

The capability is complete at the file and class level. The runtime dependencies (middleware ordering, `ContextKeys` existence, dev config override, `Log.CloseAndFlushAsync`) are stated explicitly in §8.1 and are the responsibility of `Program.cs`.

---

*End of Logging Design.*
