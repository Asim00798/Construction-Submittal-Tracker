# Setup Guide

Step-by-step instructions to run the Construction Submittal Tracker locally and prepare it for a production deployment.

---

## Table of Contents

- [Prerequisites](#prerequisites)
- [Clone and Build](#clone-and-build)
- [Configuration](#configuration)
- [Database Setup](#database-setup)
- [First Run](#first-run)
- [Verification](#verification)
- [Production Checklist](#production-checklist)
- [Troubleshooting](#troubleshooting)

---

## Prerequisites

| Tool | Version | Purpose |
|---|---|---|
| **.NET SDK** | 8.0 LTS or later | Runtime and build |
| **SQL Server** | 2019 or later (Developer, Express, or LocalDB) | Database |
| **EF Core CLI** | 8.0 or later | Migrations |
| **Git** | Any recent version | Clone |

Install the EF Core CLI if you don't have it:

```bash
dotnet tool install --global dotnet-ef --version 8.*
dotnet ef --version
```

Verify:

```bash
dotnet --version      # 8.0.x or later
dotnet ef --version   # 8.0.x
```

---

## Clone and Build

```bash
git clone <repo-url>
cd SubmittalTracker

dotnet restore
dotnet build
```

> **Gate:** `dotnet build` succeeds with no errors and no new warnings. If there are warnings, resolve them before proceeding — the project enforces warning-free builds in Domain and Application.

---

## Configuration

The application reads configuration from `SubmittalTracker.Web/appsettings.json` (base) plus `appsettings.{Environment}.json` (overrides). Three sections require per-machine configuration:

1. **Connection string** (required)
2. **File storage root** (required)
3. **Identity seed** (required for first login)

Plus one section for **logging** that has sensible defaults but should be reviewed.

### 1. Connection String

**Default in `appsettings.json`** — for local development only, with `sa` and a placeholder password. **Do not use in production, and do not commit real credentials.**

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=SubmittalTrackerDB;User Id=sa;Password=123456;TrustServerCertificate=True;"
}
```

**Development** — override with user-secrets:

```bash
cd SubmittalTracker.Web
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=SubmittalTrackerDB;Trusted_Connection=True;TrustServerCertificate=True;"
```

**Example variants:**

| Environment | Connection string |
|---|---|
| **LocalDB** | `Server=(localdb)\\MSSQLLocalDB;Database=SubmittalTrackerDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| **SQL Server Express** | `Server=.\\SQLEXPRESS;Database=SubmittalTrackerDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| **SQL Server with dedicated login** (recommended for production) | `Server=<host>;Database=SubmittalTrackerDB;User Id=SubmittalTrackerApp;Password=<from-secret-store>;Encrypt=True;TrustServerCertificate=False;` |

**Production** — never commit. Use one of:

- Environment variable: `ConnectionStrings__DefaultConnection="..."`
- Azure App Service configuration → Application settings
- Azure Key Vault reference
- AWS Secrets Manager, HashiCorp Vault, etc.

### 2. File Storage Root

Directory where uploaded submittal documents are stored on disk.

```json
"FileStorage": {
  "RootPath": "C:\\SubmittalTracker\\storage"
}
```

**Development** — any writable path:

```bash
dotnet user-secrets set "FileStorage:RootPath" "C:\\SubmittalTracker\\storage"
```

**Production requirements:**

- The path **must not be under `wwwroot/`** — files are served via authorized controller actions, not as static content.
- The directory must exist and be writable by the application's process identity.
- For IIS: use an absolute path outside the site root, e.g. `D:\AppData\SubmittalTracker\storage`.
- For containers: mount a persistent volume and point `RootPath` at the mount path.

### 3. Identity Seed (First Admin)

The application creates an initial System Administrator on first startup — but only if configured. If both fields are empty, no admin is created and you cannot log in.

```json
"Identity": {
  "Seed": {
    "AdminEmail": "",
    "AdminPassword": "",
    "AdminDisplayName": "System Administrator"
  }
}
```

**Development** — set via user-secrets before first run:

```bash
dotnet user-secrets set "Identity:Seed:AdminEmail" "admin@example.com"
dotnet user-secrets set "Identity:Seed:AdminPassword" "ChangeMe!2026-Start"
```

**The password must satisfy the policy** (enforced by `IdentityExtensions`):

- Minimum 12 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one digit
- At least one non-alphanumeric character

If the password fails the policy, the seeder logs an error and skips user creation — the app starts, but no admin exists. Check startup logs for `IdentitySeeder: could not create initial admin`.

**Production** — set via environment variables:

```bash
Identity__Seed__AdminEmail=admin@yourdomain.com
Identity__Seed__AdminPassword=<from-secret-store>
```

**After first login:** change the password immediately (via the Change Password page), then **remove the seed values from configuration** so they don't remain in the deployed environment.

### 4. Logging (Review, Defaults Are Reasonable)

The base `Serilog` configuration in `appsettings.json` is production-shaped:

- `MinimumLevel.Default: Information` — application business events
- `Microsoft.*: Warning` — framework noise suppressed
- `SubmittalTracker.Infrastructure.Persistence.Interceptors: Warning` — SQL logging disabled in production
- Two sinks: Console and rolling File (`logs/submittal-tracker-.log`, 30-day retention, 10 MB rollover)

**No action required for production.**

**For development**, create `appsettings.Development.json` if it doesn't exist:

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

This enables:

- **`Default: Debug`** — full application visibility
- **`SubmittalTracker.Infrastructure.Persistence.Interceptors: Debug`** — SQL command text appears in the console
- **`Microsoft.EntityFrameworkCore: Warning`** — but EF Core's own verbose output stays suppressed (only `LoggingInterceptor`'s clean SQL trace shows)

ASP.NET Core automatically loads this file when `ASPNETCORE_ENVIRONMENT=Development` (the default for `dotnet run`).

**Log files location:** `logs/submittal-tracker-YYYYMMDD.log` in the working directory. For IIS or containers, ensure the process has write access.

### 5. Other Settings

| Key | Default | Notes |
|---|---|---|
| `App.Name` | `SubmittalTracker.Web` | Rendered in every log event as `AppName` property |
| `App.Version` | `1.0.0` | Rendered in every log event as `Version` property. Bump on release. |
| `AllowedHosts` | `*` | Accepts any host header. In production, set to the site's actual hostname (e.g., `submittals.example.com`) to prevent host-header attacks. |

### 6. Test Configuration (`appsettings.Test.json`)

Automated tests run against their own configuration, kept separate from development. Create `SubmittalTracker.Web/appsettings.Test.json`. It is loaded only when the environment is `Test`.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SubmittalTrackerDB_Test;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "FileStorage": {
    "RootPath": "C:\\SubmittalTracker\\storage-test"
  },
  "Identity": {
    "Seed": {
      "AdminEmail": "",
      "AdminPassword": "",
      "AdminDisplayName": "Test Administrator"
    }
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Warning"
    }
  }
}
```

**Rules for the test configuration:**

- **Use a separate database.** The database name must end in `_Test`. Never point tests at the development or production database, because test runs may create and remove data.
- **Use a separate file storage path.** `FileStorage:RootPath` must not point at the development storage directory.
- **Leave the identity seed empty** unless a test specifically needs a seeded administrator. Tests that need users should create them directly.
- **Keep test output quiet.** The `Serilog` minimum level of `Warning` is optional, but it keeps test runs readable.
- **Set the environment for test runs:** `ASPNETCORE_ENVIRONMENT=Test`. Without it, the test host loads the development configuration instead.
- **Never publish this file.** `appsettings.Test.json` must not be included in any production build or deployment.

> **Note:** these keys mirror the base configuration above. Confirm them against the test project's host setup before relying on them.

---

## Database Setup

### 1. Create the Database (If It Doesn't Exist)

The EF migration creates tables but not the database. Create it manually:

```sql
CREATE DATABASE SubmittalTrackerDB;
```

Or via `sqlcmd`:

```bash
sqlcmd -S . -Q "CREATE DATABASE SubmittalTrackerDB;"
```

### 2. Apply Migrations

From the repository root:

```bash
dotnet ef database update \
  --project SubmittalTracker.Infrastructure \
  --startup-project SubmittalTracker.Web
```

> **Gate:** the command completes with `Done.` and no errors. If it fails, see [Troubleshooting](#troubleshooting).

**What gets created:**

- 22 tables total: 14 domain tables + 6 Identity tables + `Files` + `AspNetUsers`
- All foreign keys, indexes, check constraints, and unique constraints
- No seed data beyond the initial admin (created on first run, not migration)

### 3. Verify the Schema

```sql
USE SubmittalTrackerDB;
SELECT name FROM sys.tables ORDER BY name;
```

Expected tables:

```text
Acknowledgements
AspNetRoleClaims
AspNetRoles
AspNetUserClaims
AspNetUserLogins
AspNetUserRoles
AspNetUsers
AspNetUserTokens
Files
ProjectMemberships
ProjectSpecSections
Projects
ResponsibleCompanies
ReturnByOverrides
ReviewReassignments
Reviews
Revisions
SpecSections
StatusTransitions
SubmittalDocuments
Submittals
Users
```

If any are missing, the migration failed partway — drop the database and re-run `dotnet ef database update`.

---

## First Run

### 1. Run

```bash
cd SubmittalTracker.Web
dotnet run
```

The app starts on `https://localhost:5001` (or the port shown in the console).

**Expected startup logs:**

```text
[HH:mm:ss INF] [       ] [SubmittalTracker.Web] Starting SubmittalTracker.Web
[HH:mm:ss INF] [       ] [Serilog.AspNetCore.RequestLoggingMiddleware] Request starting ...
[HH:mm:ss WRN] [       ] [SubmittalTracker.Infrastructure.Security.Identity.Services.IdentitySeeder] IdentitySeeder: initial System Administrator 'admin@example.com' created. ...
```

If you see instead:

```text
[HH:mm:ss WRN] [       ] [...] IdentitySeeder: no users exist but Identity:Seed:AdminEmail / Identity:Seed:AdminPassword are not configured.
```

...then the seed values are missing (see [Identity Seed](#3-identity-seed-first-admin)).

### 2. Sign In

Navigate to `https://localhost:5001/Account/Login` and use the seed credentials you configured.

**First-login tasks:**

1. Change the password — `Account → Change Password`
2. Remove seed values from configuration (dev: `dotnet user-secrets remove "Identity:Seed:AdminPassword"`; prod: remove env vars)

### 3. First Data

As the System Administrator you can:

- **Create a responsible company** — `Companies → Create`
- **Add spec sections to the catalog** — `SpecSections → Create`
- **Create user accounts for staff** — `Users → Create` (one per role: Submitter, ProjectManager, TechnicalReviewer)

Then:

1. Log in as a Project Manager.
2. Create a project.
3. Add members (submitters and reviewers).
4. Select spec sections for the project.
5. Log in as a Submitter, create a submittal, upload a document, and submit it for review.
6. Log in as a Reviewer and record a decision.

This exercises the full lifecycle and confirms every layer is wired correctly.

---

## Verification

Minimal smoke test after setup:

| # | Action | Expected |
|:---:|---|---|
| 1 | App starts | No startup exception; `Application started` in logs |
| 2 | Navigate to `/` | Redirects to login (unauthenticated) |
| 3 | Sign in with seed admin | Redirects to dashboard |
| 4 | Create a Company | Row appears in `ResponsibleCompanies` table |
| 5 | Create a SpecSection | Row appears; code format validated on save |
| 6 | Create a Project | Only visible to the PM who created it |
| 7 | Attempt to archive a project with no submittals | Succeeds |
| 8 | Deactivate a user currently assigned as reviewer | Fails with 400 (CROSS-008) |
| 9 | Upload a `.txt` file | Fails with 400 (extension not allowed) |
| 10 | Upload a 200 MB file | Fails with 400 (size limit) |
| 11 | Correlate a request via `X-Correlation-ID` header | Logs contain the same correlation ID |
| 12 | Trigger an error (e.g., invalid form) | Error page renders with correlation ID |

If all 12 pass, the environment is configured correctly.

---

## Production Checklist

Before deploying to a real environment:

### Security

- [ ] **Connection string** is in a secret store, not `appsettings.json` (Security Design SH-01)
- [ ] **SQL login is dedicated** (`SubmittalTrackerApp`), not `sa`
- [ ] **`TrustServerCertificate=False`** in the production connection string (TLS validates the server certificate)
- [ ] **`Encrypt=True`** in the production connection string
- [ ] **HTTPS only** — HSTS enabled, HTTP redirects to HTTPS
- [ ] **`AllowedHosts`** set to the actual hostname (not `*`)
- [ ] **Seed credentials removed** from configuration after first login
- [ ] **Admin password changed** from the seed value on first login
- [ ] **Logs directory** not under `wwwroot/`; not web-accessible
- [ ] **File storage directory** outside `wwwroot/`; not web-accessible

### Configuration

- [ ] `App.Version` bumped to the release version
- [ ] `App.Name` correct
- [ ] Environment is `Production` (`ASPNETCORE_ENVIRONMENT=Production`)
- [ ] `appsettings.Production.json` (if used) contains only non-sensitive overrides
- [ ] `appsettings.Test.json` is not included in the published output
- [ ] Serilog `MinimumLevel.Default` is `Information` (not `Debug`)

### Database

- [ ] Migrations applied (`dotnet ef database update` or script run by deployment)
- [ ] Backup scheduled (daily minimum, retention per business policy)
- [ ] Restore drill performed at least once

### File Storage

- [ ] `RootPath` exists, is writable by the app process, and is on persistent storage
- [ ] Backups include the file storage directory (in addition to SQL)
- [ ] Storage capacity monitored

### Operations

- [ ] Health endpoint responds 200 (`/health`)
- [ ] Log file rotation confirmed working (check after 24 hours)
- [ ] `Log.CloseAndFlushAsync()` is in `Program.cs` `finally` block — otherwise logs written in the final moments before shutdown are lost
- [ ] HTTPS certificate valid and not expiring within 30 days
- [ ] Monitoring: at minimum, capture `Warning`- and `Error`-level logs

---

## Troubleshooting

### `dotnet ef database update` fails

**Error:** `A network-related or instance-specific error occurred while establishing a connection`

**Fix:** The SQL Server instance name is wrong in the connection string. Verify:

```bash
sqlcmd -S . -Q "SELECT @@VERSION;"
```

Adjust `Server=` in the connection string to match.

---

**Error:** `The INSERT statement conflicted with the FOREIGN KEY constraint`

**Fix:** You're applying a migration that references a table not yet created. This shouldn't happen with `InitialCreate` — verify you're not skipping migrations. Run `dotnet ef database update` from a clean database.

---

**Error:** `Conversion failed when converting the varchar value ... to data type int`

**Fix:** Stale migration. Drop the database, verify the connection string, and re-run:

```bash
sqlcmd -S . -Q "DROP DATABASE SubmittalTrackerDB;"
dotnet ef database update --project SubmittalTracker.Infrastructure --startup-project SubmittalTracker.Web
```

---

### App Fails at Startup With `A circular dependency was detected`

**Cause:** DI cycle in the composition root — most commonly `BaseEntityAuditInterceptor` (or another interceptor) injecting a service that transitively depends on `SubmittalTrackerDbContext`.

**Fix:** Verify the interceptor injects `IHttpContextAccessor` (singleton), not `ICurrentUserService`. See Logging Design §8.3.

---

### App Starts but Login Fails With "Invalid Credentials"

**Causes:**

1. Seed values not set — check startup logs for `IdentitySeeder: no users exist but...`
2. Seed password failed policy — check logs for `could not create initial admin`
3. `AspNetUsers` has the row but `Users` doesn't (orphaned Identity row) — check:

```sql
SELECT u.Id, u.Email, b.UserId AS BusinessUserId
FROM AspNetUsers u LEFT JOIN Users b ON u.Id = b.UserId
WHERE b.UserId IS NULL;
```

If rows appear, the business user was never created. Delete the orphan from `AspNetUsers` and restart:

```sql
DELETE FROM AspNetUsers WHERE Id = '<orphan-id>';
```

Then restart the app — the seeder runs again and creates both rows.

---

### SQL Commands Not Appearing in Development Logs

**Cause:** `appsettings.Development.json` missing, or the override not applied.

**Fix:**

1. Verify `appsettings.Development.json` exists in `SubmittalTracker.Web/` with `"Default": "Debug"` and `"SubmittalTracker.Infrastructure.Persistence.Interceptors": "Debug"`.
2. Verify `ASPNETCORE_ENVIRONMENT=Development`:

```bash
echo $ASPNETCORE_ENVIRONMENT      # or: echo %ASPNETCORE_ENVIRONMENT% on Windows
```

If empty, `dotnet run` defaults to Development — but if you set it to Production accidentally, the override is not applied.

---

### File Upload Fails With "File Type '.pdf' Is Not Allowed"

**Cause:** The extension allowlist in `FileUploadValidator` is case-sensitive on the extension string before normalization. Verify the file's extension actually matches (e.g., `.PDF` vs `.pdf` — both should be accepted via `OrdinalIgnoreCase`, but a malformed extension like `.pdf.tmp` won't be).

**Fix:** Confirm the extension is one of: `.pdf .dwg .docx .xlsx .png .jpg .zip`.

---

### File Upload Fails With "File Content Does Not Match the '.pdf' Extension"

**Cause:** The uploaded file's magic bytes don't match the extension. This is intentional — the validator checks magic bytes for `.pdf`, `.png`, `.jpg`.

**Fix:** Verify the file is genuinely that type. If it's a valid PDF that fails the check, the file may be malformed or the first bytes are corrupted. Try a different PDF.

---

### Logs Directory Is Not Writable

**Error:** `System.UnauthorizedAccessException: Access to the path 'logs/' is denied`

**Cause:** The application's process identity does not have write permission to the working directory's `logs/` folder.

**Fix:**

- **IIS:** grant `IIS_IUSRS` modify permission on the site's working directory.
- **Docker:** the container must run with a non-read-only filesystem, or `logs/` must be a mounted writable volume.
- **Linux/systemd:** the service user needs write permission on the working directory.

Alternatively, set an absolute log path in `appsettings.json`:

```json
"path": "C:\\Logs\\SubmittalTracker\\submittal-tracker-.log"
```

And ensure the process can write there.

---

## Additional Resources

- **Architecture Design** — `docs/architecture-design/`
- **Security Design** — `docs/technical-design/capabilities/security_design.md`
- **Logging Design** — `docs/technical-design/capabilities/logging_design.md`
- **File Storage Design** — `docs/technical-design/capabilities/file_storage_design.md`
- **Data Model** — `docs/data-model/`

---

## Support

For setup issues not covered here, capture the following before opening a ticket:

1. The full startup log (first 30 lines)
2. `dotnet --version` and `dotnet ef --version`
3. The `appsettings.json` file with sensitive values redacted
4. The output of `SELECT @@VERSION;` from the target SQL Server
5. The correlation ID from any error page shown in the browser
