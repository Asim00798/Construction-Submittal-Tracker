# Security Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — Security Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 1.0 |
| **Status** | Initial Specification |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.1, Data Model v1.1, TRD v1.3 |
| **Position in Document Set** | Document 7 of 8 |

---

## 1. What Is Security Design?

Security Design specifies the end-to-end design of the security capability — how users authenticate, how identity is managed across the Identity store and business data, how access is authorized at each layer, how secrets are handled, and how transport is secured.

It is a capability document (see Technical Design Overview §3.1): it slices through all four layers. Authentication middleware is Presentation-assembled; Identity integration is Infrastructure; authorization is enforced at both Presentation (policy declarations) and Application (defense-in-depth); secrets and HTTPS span the whole application.

### What Security Design does not cover

- Composition root structure and middleware pipeline order — Presentation Design §11.
- Persistence contracts, feature service patterns, exception taxonomy — Application Design.
- Domain invariants and state machine — Domain Design.
- DbContext and persistence implementation — Infrastructure Design.
- File storage — File Storage Design.

Where Security Design references a contract or type from another layer (e.g., `IUserQueryService`, `SubmittalTrackerDbContext`, `ICurrentUserService`), that item is owned by its respective document and referenced here.

---

## 2. Traceability and Constraints

### 2.1 Traceability

| Section | Derived from |
|---|---|
| §3 Authentication | Architecture Design §6.1, Requirements Document TRD §3.1, TR-SR-002 |
| §4 Identity Management | Architecture Design §6.2, §5.8, Data Model EX-03 |
| §5 Authorization | Architecture Design §6.3–§6.5, §12, Requirements Document TRD §5.2 |
| §6 Secrets Handling | Architecture Design §14.5, Infrastructure Design §14.7 |
| §7 HTTPS and Transport Security | Architecture Design §14.5, Requirements Document TRD §5 |

### 2.2 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | Cookie-based authentication via ASP.NET Core Identity — not JWT, not token-based. | Architecture Design §6.1 |
| C-02 | Business role is authoritative — Identity roles are not used. | Architecture Design §5.8, §11.6 |
| C-03 | Single-tenant deployment — no tenant identifier, no cross-tenant access. | Architecture Design §13.5 |
| C-04 | System Administrator bypasses project membership checks per RD TR-FR-008. | Requirements Document TRD §3.1 |
| C-05 | Password policy: minimum 12 characters, complexity enforced. | Requirements Document TR-SR-002 |
| C-06 | Lockout: 5 failed attempts, 15-minute lockout. | Requirements Document TRD §5.1 |
| C-07 | Session idle expiry: 60 minutes. | Architecture Design §6.1 |
| C-08 | No self-registration, no invitation email, no forced password change on first login. | Business Model v1.9 §7.4 |
| C-09 | HTTPS enforced; HSTS in production; secure cookie. | Architecture Design §14.5 |
| C-10 | Secrets never in source control. | Architecture Design §14.5 |
| C-11 | CSRF protection: token generation + validation. | Architecture Design §14.5 |

---

## 3. Authentication

### 3.1 Authentication Mechanism and Configuration

Cookie-based authentication via ASP.NET Core Identity. Server-rendered MVC, not SPA.

| # | Convention |
|:---:|---|
| AU-01 | Identity is configured via `services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(...)`. |
| AU-02 | Identity uses EF Core stores (`AddEntityFrameworkStores<SubmittalTrackerDbContext>()` — DbContext owned by Infrastructure Design). |
| AU-03 | No token providers for password reset in v1 — password reset is admin-driven (see §3.8). |
| AU-04 | Authentication is invoked via `services.AddAuthentication()` + `services.AddIdentity()` — no JWT bearer or other token middleware. |
| AU-05 | Authentication middleware is registered in the pipeline before authorization. Pipeline order is owned by Presentation Design §11.3. |

### 3.2 Cookie Configuration and Security Attributes

| Attribute | Value |
|---|---|
| `HttpOnly` | `true` |
| `Secure` | `true` in production; `false` in development |
| `SameSite` | `Strict` |
| Cookie name | `.SubmittalTracker.Auth` |
| Expiration | 60 minutes idle |
| Sliding expiration | `true` (renew on activity) |

### 3.3 Password Policy

| Rule | Value |
|---|---|
| Minimum length | 12 characters |
| Require uppercase | `true` |
| Require lowercase | `true` |
| Require digit | `true` |
| Require non-alphanumeric | `true` |
| Maximum length | 128 characters (prevents abuse) |

These match Requirements Document TR-SR-002.

### 3.4 Lockout Policy

| Rule | Value |
|---|---|
| Max failed attempts | 5 |
| Lockout duration | 15 minutes |
| Lockout on new users | `true` (prevents enumeration attacks) |

### 3.5 Session Lifetime and Idle Expiration

| Rule | Value |
|---|---|
| Idle timeout | 60 minutes |
| Absolute timeout | Not enforced in v1 |
| Session renewal | On each request (sliding) |
| Explicit logout | Ends the session immediately |

### 3.6 Login and Logout Flow

**Login:**

1. User submits email + password to the login action.
2. Controller invokes `SignInManager.PasswordSignInAsync`.
3. On success: redirect to the originally requested URL or dashboard.
4. On failure: re-render login page with generic error message (no user enumeration).

**Logout:**

1. User clicks logout.
2. Controller invokes `SignInManager.SignOutAsync`.
3. Redirect to the login page.

### 3.7 Password Change Flow

1. User navigates to "Change Password."
2. Submits current password + new password + confirmation.
3. Controller invokes `UserManager.ChangePasswordAsync`.
4. On success: redirect with confirmation message.
5. On failure: re-render with error.

### 3.8 Password Reset Flow

Password reset is admin-driven in v1 (Business Model §7.4 — no self-service, no email delivery):

1. User reports inability to log in.
2. System Administrator navigates to the user management page.
3. Selects the user and clicks "Reset Password."
4. Administrator enters a new password (or the system generates one).
5. Administrator shares the new password out-of-band.
6. User logs in with the new password and may change it.

> **Rationale:** No email delivery in v1 means self-service password reset cannot function. Admin-driven reset is the only viable path.

---

## 4. Identity Management

### 4.1 Identity User Type Design

`ApplicationUser : IdentityUser<Guid>` in `Infrastructure/Identity/`.

| # | Convention |
|:---:|---|
| IU-01 | The user type extends `IdentityUser<Guid>` with a `Guid` key. |
| IU-02 | The user type adds no additional properties. All business data (role, display name, status) lives on the business `User` entity. |
| IU-03 | The user type is internal to Infrastructure. |
| IU-04 | The user type is not exposed to Application or Domain. |

### 4.2 Identity User Store Wiring

| # | Convention |
|:---:|---|
| US-01 | Identity uses the standard EF Core `UserStore` (via `AddEntityFrameworkStores`). |
| US-02 | No custom user store is required. |
| US-03 | `UserManager<ApplicationUser>` and `SignInManager<ApplicationUser>` are registered by `AddIdentity`. |

### 4.3 Identity Configuration vs. Business Configuration Split

| Configuration | Store |
|---|---|
| Email, password hash, security stamp, lockout counters | Identity (`AspNetUsers`) |
| Display name, role, active status | Business user (`Users`) |

| # | Convention |
|:---:|---|
| IC-01 | Business data is never stored on `ApplicationUser`. |
| IC-02 | Authentication data is never stored on the business `User` entity. |
| IC-03 | The two records share the same `Guid` identifier (the business `User.UserId` equals `ApplicationUser.Id`). |
| IC-04 | Updates to shared fields (e.g., email) are coordinated by the user-provisioning service when created. Email changes after creation are not supported in v1. |

### 4.4 User Provisioning Coordination

The user-provisioning contract is defined in Application Design §2.7 (`IUserProvisioningService`). Its implementation is in Infrastructure and is specified here because it coordinates Identity and business-user persistence — a security-adjacent concern.

The user-provisioning operation is the only path for creating a user. No direct `UserManager.CreateAsync` calls exist outside the user-provisioning implementation. No direct `IUserRepository.Add` calls exist outside the user-provisioning implementation.

### 4.5 Current User Resolution

The current-user contract is defined in Application Design §2.6 (`ICurrentUserService`). Its implementation is in Infrastructure and is specified here because it coordinates the authenticated principal with business-user data.

| # | Convention |
|:---:|---|
| CR2-01 | `ICurrentUserService` is scoped — one instance per request. |
| CR2-02 | The business user is loaded once per request and cached in the service. |
| CR2-03 | Loading the business user does not use the user repository (to avoid circular dependency). It queries the `DbContext` directly from within Infrastructure. |
| CR2-04 | If the authenticated principal's user ID does not resolve to a business user, the service returns null state — this indicates a data integrity issue (deactivated or orphaned user) and is logged at `Warning`. |

### 4.6 Role Source of Truth

| # | Convention |
|:---:|---|
| RT-01 | The business `User.Role` property is the sole authoritative source of a user's role. |
| RT-02 | Identity roles are not used. `AspNetRoles` and `AspNetUserRoles` tables are not populated and not queried. |
| RT-03 | `UserManager.AddToRoleAsync` is never called. |
| RT-04 | Authorization policies read the role from the business user via `ICurrentUserService`, not from `ClaimsPrincipal.IsInRole`. |
| RT-05 | If a user needs a different role, the existing account is deactivated and a new account is created (per Business Model §7.4). Role change is not supported. |

### 4.7 Identity Data Isolation

| # | Convention |
|:---:|---|
| IDI-01 | Identity tables (`AspNetUsers`, etc.) are accessed only by Infrastructure's identity services. |
| IDI-02 | No Application or Domain code queries Identity tables directly. |
| IDI-03 | Business user data is accessed via `IUserRepository` and `IUserQueryService` (Application Design §2.2, §2.3). |
| IDI-04 | The boundary between Identity data and business data is enforced by architecture tests: no Application or Domain type references `ApplicationUser` or Identity framework types. |

---

## 5. Authorization

### 5.1 Policy Definitions

The following policies are registered in the composition root (invocation is Presentation Design §11.1):

| Policy | Requirement |
|---|---|
| `SubmitterOnly` | Current user's business role is Submitter |
| `ProjectManagerOnly` | Current user's business role is Project Manager |
| `TechnicalReviewerOnly` | Current user's business role is Technical Reviewer |
| `SystemAdministratorOnly` | Current user's business role is System Administrator |
| `ProjectMember` | Current user is a member of the project the resource belongs to (or System Administrator) |
| `AssignedReviewer` | Current user is the assigned reviewer on the specific revision |
| `SubmitterOrProjectManager` | Current user's business role is Submitter or Project Manager |

| # | Convention |
|:---:|---|
| PD-01 | Policies are registered via `services.AddAuthorization(options => options.AddPolicy(...))` in the composition root. |
| PD-02 | Policies that require role checks use a shared requirement type that reads the business role from `ICurrentUserService`. |
| PD-03 | Policies that require resource-level checks use a custom `IAuthorizationHandler`. |

### 5.2 Custom Authorization Handler Designs

**Role-based handler:** A shared handler that satisfies any policy requiring a specific role. Reads the current user's role via `ICurrentUserService` and compares it to the required role.

**Project-membership handler:** Satisfies the `ProjectMember` policy. Reads the current user via `ICurrentUserService`. If the user is a System Administrator, satisfies the requirement. Otherwise, checks whether the current user is in the project's membership via the Projects module's query contract (`IProjectQueryService` — Application Design §2.3). Caches membership lookups per request to avoid redundant queries.

**Assigned-reviewer handler:** Satisfies the `AssignedReviewer` policy. Loads the specific submittal and checks whether the current user is the assigned reviewer for the current revision.

| # | Convention |
|:---:|---|
| AH-01 | Handlers are registered as scoped services in DI. |
| AH-02 | Handlers do not throw exceptions — they call `context.Succeed(...)` or `context.Fail(...)`. |
| AH-03 | Handlers may query the database via query contracts or `ICurrentUserService`. |
| AH-04 | The system administrator bypass is implemented inside the `ProjectMember` handler, not by a separate policy. |

### 5.3 Resource-Based Authorization Checks

For operations that require checking the resource (e.g., "can this user acknowledge this submittal?"), the code uses `IAuthorizationService.AuthorizeAsync(user, resource, policy)`.

**Where checks happen:**

- Controllers check resource-based policies before invoking the service. If unauthorized, they return `Forbid()`.
- Application services perform a defense-in-depth check before mutation.

| # | Convention |
|:---:|---|
| RB-01 | Resource-based checks happen at both controller and service layers. Controller prevents unnecessary work; service enforces the final rule. |
| RB-02 | The service's check throws `AuthorizationException` (Application Design §4.2.2) on failure. |
| RB-03 | When the resource does not exist, the controller returns `NotFound()` — not `Forbid()` — to prevent resource enumeration attacks. |

### 5.4 Defense-in-Depth Pattern

Authorization at each layer is deliberate:

| Layer | Purpose |
|---|---|
| Controller | Prevent unauthorized requests from entering the Application layer at all (performance, surface reduction) |
| Service | Ensure authorization even if the controller's check is bypassed or misconfigured |
| Handler | Reusable logic for the specific authorization rules |

| # | Convention |
|:---:|---|
| DD-01 | Every state-changing operation is protected at controller **and** service. |
| DD-02 | Read operations are protected at controller; services perform additional scoping (e.g., filter to user's projects) rather than authorization checks. |
| DD-03 | Authorization failures are logged at `Warning` with the user, operation, and resource. |

### 5.5 System Administrator Exception Handling

The System Administrator role bypasses project membership checks per Requirements Document TR-FR-008.

| # | Convention |
|:---:|---|
| SA-01 | The bypass is implemented inside the `ProjectMember` authorization handler, not by the caller. |
| SA-02 | The bypass applies to project membership only. It does not bypass role requirements (e.g., a System Administrator still needs to be a Submitter to submit a submittal on their own behalf, though in practice System Administrators rarely perform business operations). |
| SA-03 | The bypass is documented in the handler's XML doc comment for future maintainers. |

### 5.6 Unauthorized and Forbidden Response Handling

| Scenario | Response |
|---|---|
| Unauthenticated user attempts to access a protected resource | Redirect to login (cookie middleware default) |
| Authenticated user attempts an action requiring a role they do not have | HTTP 403 (Forbidden) with a user-friendly error page |
| Authenticated user attempts an action on a resource they do not have access to | HTTP 404 (Not Found) — do not reveal that the resource exists |
| Authorization throws `AuthorizationException` from Application | HTTP 403, mapped by the global exception handler (Application Design §4.2.4) |

---

## 6. Secrets Handling

| # | Convention |
|:---:|---|
| SH-01 | Connection strings and storage credentials are never in source-controlled files. |
| SH-02 | In development: user secrets or environment variables. |
| SH-03 | In staging and production: environment variables or cloud secret storage (e.g., Azure Key Vault). |
| SH-04 | Secret values are validated at startup; missing secrets fail startup. Validation is invoked from the composition root (Presentation Design §11.4). |
| SH-05 | Secrets are never logged (Application Design §4.4.3 LG-06). |

---

## 7. HTTPS and Transport Security

| # | Convention |
|:---:|---|
| HT-01 | HTTPS is enforced via `UseHttpsRedirection()` in the pipeline (pipeline order owned by Presentation Design §11.3). |
| HT-02 | HSTS is enabled in production via `UseHsts()`. |
| HT-03 | The authentication cookie is `Secure` in production (§3.2). |
| HT-04 | Any HTTP request to a state-changing endpoint is redirected to HTTPS. |

---

*End of Security Design.*
