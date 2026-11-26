# File Storage Design

---

## Document Information

| Field | Details |
|---|---|
| **Document Type** | Technical Design — File Storage Design |
| **Project** | Submittal Tracker |
| **Business Domain** | Construction Project Management |
| **Version** | 2.0 |
| **Status** | Initial Specification (amended for Domain minimalism) |
| **Aligned With** | Architecture Design v2.1, Domain Model v1.1, Data Model v1.2, TRD v1.3, ADR-0007, ADR-0014 |
| **Position in Document Set** | Document 8 of 8 |

---

## 1. What Is File Storage Design?

File Storage Design specifies the end-to-end design of the file storage capability — how users upload and download documents attached to submittals, where file metadata is persisted, how files are validated and stored, how failures are handled, and how the storage backend can be swapped.

It is a capability document (see Technical Design Overview §3.1): it slices through all four layers. The storage contract is defined in Application; the implementation is in Infrastructure; upload and download flows involve the Presentation layer's controllers; authorization and file validation involve the Application layer; and the storage backend choice is a deployment concern with operational consequences.

> **Design principle — the domain knows only the file's identity.** A `SubmittalDocument` carries a `FileReference` value object containing a single `Guid FileId`. It does not carry `FileName`, `ContentType`, `SizeBytes`, `StoragePath`, or `FileDescription`. Those are persistence and orchestration concerns owned by the file storage capability and exposed to the rest of the application through the storage contract. This separation keeps the domain model focused on business semantics (a document attached to a revision) and isolates the storage-shaped metadata behind a clean capability boundary.

### What File Storage Design does not cover

- The `IFileStorageService` contract definition and semantics — Application Design §2.5.
- Submittal lifecycle and document association with revisions — Domain Design, Application Design, Infrastructure Design.
- Authentication and authorization mechanics — Security Design.
- Composition root and middleware pipeline — Presentation Design.
- General document management, document collaboration, document markup — out of scope (per Business Model §12.2).

Where File Storage Design references a contract or type from another layer (e.g., `IFileStorageService`, `FileReference`, `SubmittalDocument`), that item is owned by its respective document and referenced here.

---

## 2. Traceability and Constraints

### 2.1 Traceability

| Section | Derived from |
|---|---|
| §3 Storage Contract Reference | Application Design §2.5, Data Model §3.2 |
| §4 File Metadata Store | Data Model §3.2, ADR-0014 (shared schema) |
| §5 Local File System Implementation | Architecture Design §7.4, Infrastructure Design (implementation patterns) |
| §6 Path Generation and Traversal Protection | Architecture Design §14.5 |
| §7 Upload Validation Flow | Requirements Document TR-FR-033, TR-FR-034, Architecture Design §7.4.2 |
| §8 Download Authorization Flow | Architecture Design §14.5, Requirements Document TR-SR-005 |
| §9 Partial-Failure Handling | Architecture Design §7.4.3 |
| §10 Orphan File Handling | Architecture Design §7.4.3 |
| §11 Alternative Implementations | Architecture Design §13.4, §7.4 |

### 2.2 Constraints from Upstream Documents

| # | Constraint | Source |
|:---:|---|---|
| C-01 | File storage is a capability, not a domain module. No files belong to a specific module's domain — documents are associated with submittal revisions. | Module Design §2.1 |
| C-02 | The contract is owned by Application (Common module), the implementation by Infrastructure. Application never references the storage mechanism. | Application Design §2.5 |
| C-03 | Files are stored outside the web root. Never served as static content. Downloads go through an authorized controller action. | Architecture Design §14.5, Requirements Document TR-SR-005 |
| C-04 | Content type allowlist: PDF, DWG, DOCX, XLSX, PNG, JPG, ZIP. | Requirements Document TR-FR-033 |
| C-05 | Maximum file size: 100 MB. | Requirements Document TR-FR-033 |
| C-06 | Path traversal protection on read. | Architecture Design §14.5 |
| C-07 | Partial-failure ordering: file bytes first, then database. | Architecture Design §7.4.3 |
| C-08 | Storage backend must be swappable without touching Application. | Architecture Design §7.4, §13.4 |
| C-09 | The domain entity `SubmittalDocument` holds a `FileReference` value object (`Guid FileId`) and nothing else — file metadata is a capability concern. | Domain Model V3, amended 2026-11-16 |
| C-10 | File metadata is persisted in a `Files` table owned by the file storage capability, in the shared schema. | Data Model §3.2 (amended) |
| C-11 | Cross-module reads and writes go through the capability contract, not through direct entity navigation. | Module Design §2.5, §2.6 |

---

## 3. Storage Contract Reference

The `IFileStorageService` contract is defined in Application Design §2.5 and lives in the Common module. It exposes four asynchronous operations:

```csharp
Task<Guid> SaveAsync(
    Stream content,
    string fileName,
    string contentType,
    string? description,
    CancellationToken ct = default);

Task<FileMetadataDto> GetMetadataAsync(
    Guid fileId,
    CancellationToken ct = default);

Task<Stream> OpenReadAsync(
    Guid fileId,
    CancellationToken ct = default);

Task DeleteAsync(
    Guid fileId,
    CancellationToken ct = default);
```

- **`SaveAsync`** — writes file bytes to storage and stages the corresponding `Files` row in the current unit-of-work scope. Returns the generated `FileId`. The caller commits via `IUnitOfWork.SaveChangesAsync`. If the caller never commits, the file bytes are orphaned (per §10) but the `Files` row is not persisted.
- **`GetMetadataAsync`** — returns the file's metadata (`FileId`, `FileName`, `ContentType`, `SizeBytes`, `StoragePath`, `Description`, `CreatedAt`, `CreatedByUserId`). Throws `NotFoundException` if the `FileId` does not exist.
- **`OpenReadAsync`** — resolves the metadata for the given `FileId`, then returns a readable stream over the underlying storage. Path traversal protection applies (§6). Throws `NotFoundException` if the file is missing.
- **`DeleteAsync`** — removes the file bytes and the `Files` row. Idempotent — deleting a non-existent `FileId` succeeds silently.

**`FileMetadataDto`** (in Common) — the projection returned by `GetMetadataAsync`, consumed by any module that needs file metadata (currently Submittals for the download flow). It contains:

```csharp
public sealed record FileMetadataDto(
    Guid FileId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string StoragePath,
    string? Description,
    DateTimeOffset CreatedAt,
    Guid? CreatedByUserId);
```

**`FileReference`** (in Domain, Common) — a domain value object that carries a `Guid FileId`. It is the only file-related concept visible to the domain layer. Constructed via `FileReference.Create(Guid fileId)`; throws `ValueObjectValidationException` on empty input. Domain entities reference files through this value object, never through metadata.

What this document specifies is (a) the storage backend implementation, (b) the metadata store (`Files` table) and its persistence, (c) the upload and download flows that surround the contract, and (d) the operational concerns (partial failure, orphan files, alternative backends). The contract's method signatures, validation semantics, and visibility rules are not restated here.

---

## 4. File Metadata Store

### 4.1 Ownership

File metadata is a capability concern, not a domain concern. The domain (`SubmittalDocument`) holds only the file's identifier (`FileReference.FileId`). The metadata itself — `FileName`, `ContentType`, `SizeBytes`, `StoragePath`, `FileDescription` — is persisted in the `Files` table, owned by the file storage capability and accessible only through `IFileStorageService`.

This keeps the domain model minimal (per constraint C-09) while ensuring metadata persistence is atomic with the file bytes and with the entity that references the file.

### 4.2 Schema

The `Files` table lives in the shared schema (per ADR-0014) and is declared in Data Model §3.2. Its shape:

| Column | Type | Nullability | Notes |
|---|---|:---:|---|
| `FileId` | `UNIQUEIDENTIFIER` | NOT NULL | Primary key. Generated by the storage implementation at save time. |
| `FileName` | `NVARCHAR(255)` | NOT NULL | Original filename provided by the client. Preserved verbatim for display. |
| `ContentType` | `NVARCHAR(100)` | NOT NULL | Declared MIME type; validated against the allowlist and the file signature. |
| `SizeBytes` | `BIGINT` | NOT NULL | Size of the stored file in bytes. |
| `StoragePath` | `NVARCHAR(500)` | NOT NULL | Opaque storage key. Server-generated (§5). Never derived from user input. |
| `FileDescription` | `NVARCHAR(500)` | NULL | Optional description supplied at upload time. |
| `CreatedAt` | `DATETIMEOFFSET(7)` | NOT NULL | Set by interceptor at insert (via `BaseEntity`). |
| `CreatedByUserId` | `UNIQUEIDENTIFIER` | NULL | Set by interceptor at insert. FK to `Users.UserId`. |

**Indexes:**

- Primary key on `FileId` (clustered).
- Unique index on `StoragePath` (`UX_Files_StoragePath`) — the storage path is unique by construction, but the index protects against implementation bugs.

### 4.3 Entity (Infrastructure)

`Files` maps to an Infrastructure-internal `File` entity (`SubmittalTracker.Infrastructure.FileStorage.File`) — not exposed to Application or Domain. The entity is materialized only by the storage implementation and by the `Files` table's EF configuration. Application sees only `IFileStorageService` and `FileMetadataDto`.

### 4.4 Relationship to SubmittalDocuments

Data Model §3.2 (amended) declares `SubmittalDocuments.FileId : UNIQUEIDENTIFIER NOT NULL` with FK to `Files.FileId`. The `SubmittalDocuments` table no longer carries the five metadata columns directly; it references `Files` through `FileId`.

> **Cross-module read rule:** the Submittals module reads file metadata via `IFileStorageService.GetMetadataAsync(fileId)` — never via navigation or joined query. The relationship is by identifier only, consistent with ADR-0014 §Rule 4 and the cross-module read pattern.

---

## 5. Local File System Implementation

`LocalFileStorageService : IFileStorageService` in `Infrastructure/FileStorage/`.

| # | Convention |
|:---:|---|
| FSI-01 | The implementation is internal. |
| FSI-02 | Files are stored under the configured root path (`FileStorage:RootPath`), outside the web root. |
| FSI-03 | Storage names are generated via `Guid.NewGuid().ToString("N") + Path.GetExtension(fileName)`. The original filename is preserved in the `Files` table (`FileName` column) — never in the physical path. |
| FSI-04 | `SaveAsync` writes the stream to the generated path, computes the file size, stages a `File` entity in the scoped `DbContext`, and returns the generated `FileId`. The `Files` row is committed when the caller commits the unit of work. |
| FSI-05 | `GetMetadataAsync` loads the `File` entity by `FileId` and returns a `FileMetadataDto`. Throws `NotFoundException` if not found. |
| FSI-06 | `OpenReadAsync` verifies the resolved path is under the configured root (path traversal protection — see §6). If not, throws `SecurityException`. If the `FileId` doesn't exist, throws `NotFoundException`. |
| FSI-07 | `DeleteAsync` removes the file bytes if they exist and stages the `File` entity for deletion. Deleting a non-existent `FileId` succeeds silently. |
| FSI-08 | All file I/O is async where the underlying API supports it. |
| FSI-09 | File permissions are set to allow only the application's identity to read and write (where the OS supports it). |

### Storage layout

- Flat structure under the root — no subdirectory hierarchy in v1.
- Original filename preserved in the `Files` table (`FileName` column).
- Storage path stored as an opaque string in the `Files` table (`StoragePath` column).

### Why SaveAsync stages the row rather than committing

The file bytes must be persisted to disk before the entity's row is committed (per PF-01 in §9). If `SaveAsync` also committed the `Files` row immediately, the `Files` row would be orphaned whenever the caller's transaction rolled back — a worse failure mode than an orphaned file, because it leaves a database row pointing at bytes that may or may not exist by the time the transaction logic completes. Staging the row lets the caller include it in the same transaction as `SubmittalDocument`, so both commit or both roll back. The file bytes on disk are the only artefact that can be orphaned — and that's expected and documented (§10).

---

## 6. Path Generation and Traversal Protection

### Path generation

- On save: `Path.Combine(rootPath, $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}")`.
- Original filename never becomes part of the physical path.

### Traversal protection

- On read or delete: resolve the given storage path via `Path.GetFullPath(Path.Combine(rootPath, storagePath))`.
- Verify the resolved path starts with the root path via `resolvedPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase)`.
- If the check fails, throw `SecurityException`.

| # | Convention |
|:---:|---|
| PT-01 | Storage paths are server-generated. The client-supplied filename is preserved as metadata only and never becomes part of the storage path. |
| PT-02 | Traversal protection is applied on every read and delete operation — not only on paths that look suspicious. |
| PT-03 | The root path is normalized once at startup; every read and delete normalizes the input path the same way before comparison. |
| PT-04 | Case comparison uses `OrdinalIgnoreCase` to match Windows filesystem semantics (the production deployment target). |

---

## 7. Upload Validation Flow

When a user uploads a file:

1. Controller receives the file. If no file or file is empty, returns validation error.
2. Controller delegates to the Application service with the file stream, filename, content type, and optional description.
3. Application service validates:
   - Content type against the allowlist (PDF, DWG, DOCX, XLSX, PNG, JPG, ZIP).
   - File size against the configured maximum (100 MB per TR-FR-033).
   - First bytes for magic-byte signature (PDF, PNG, JPG where applicable).
   - On failure, throws a domain exception (`InvariantViolationException` or `ValueObjectValidationException`).
4. Application service calls `IFileStorageService.SaveAsync(...)`. The implementation writes bytes to disk, stages the `File` entity in the `DbContext`, and returns the new `FileId`.
5. Application service constructs a `SubmittalDocument` with `FileReference.Create(fileId)` and adds it to the current revision via the domain method.
6. Application service commits via `IUnitOfWork.SaveChangesAsync`. Both the `Files` row and the `SubmittalDocument` row commit atomically.

| # | Convention |
|:---:|---|
| UF-01 | Content type validation is by both the declared MIME type and the file signature (defense in depth). |
| UF-02 | Rejected files are not saved to storage — validation happens before `SaveAsync`. |
| UF-03 | The original filename is preserved for display (in `Files.FileName`); the storage path is server-generated. |
| UF-04 | The file stream is disposed by the controller after the service call. |
| UF-05 | File bytes are written to disk before the `Files` row is committed (per C-07). The `Files` row is staged in the same transaction as `SubmittalDocument` — they commit together or not at all. |

### Configuration keys owned by this document

- `FileStorage:RootPath`
- `FileStorage:MaxFileSizeBytes`
- `FileStorage:AllowedContentTypes`

---

## 8. Download Authorization Flow

When a user downloads a file:

1. Controller receives the request with the document identifier (which internally resolves to a `FileId` via the Application service's submittal lookup).
2. Controller invokes the Application service to confirm authorization and to resolve the `FileId`.
3. Application service verifies:
   - The document exists (via `ISubmittalQueryService`).
   - The current user has access to the document's submittal (project membership, per Security Design §5).
4. Application service calls `IFileStorageService.GetMetadataAsync(fileId)` to obtain `FileName` and `ContentType` (needed by the response).
5. Application service returns the metadata to the controller.
6. Controller calls `IFileStorageService.OpenReadAsync(fileId)` to get the byte stream.
7. Controller returns a `FileStreamResult` with the original `FileName` and `ContentType` from the metadata.

| # | Convention |
|:---:|---|
| DF-01 | Downloads are never served as static content. Always through an authorized controller action. |
| DF-02 | The content type served matches the stored content type (`Files.ContentType`). |
| DF-03 | The filename served matches the stored original filename (`Files.FileName`). |
| DF-04 | Authorization failures return 404, not 403, to prevent resource enumeration. |
| DF-05 | The storage path never appears in the response — only `FileName` and `ContentType` reach the client. |

---

## 9. Partial-Failure Handling

> **Order of operations:** file bytes first, metadata + entity in the transaction.

When creating a `SubmittalDocument`:

1. `IFileStorageService.SaveAsync` writes file bytes to disk and stages a `Files` row in the scoped `DbContext` (see §5 FSI-04).
2. The Application service constructs the `SubmittalDocument` entity and adds it to the revision.
3. The Application service calls `IUnitOfWork.SaveChangesAsync`, committing both the `Files` row and the `SubmittalDocument` row in one transaction.
4. If the commit succeeds: file bytes on disk, `Files` row, and `SubmittalDocument` row are all consistent.
5. If the commit fails: the transaction rolls back — the `Files` row and `SubmittalDocument` row are not persisted. The file bytes on disk are orphaned (per §10).

| # | Convention |
|:---:|---|
| PF-01 | File bytes are written to storage before the database transaction begins. |
| PF-02 | If the database transaction fails, the orphan file bytes are not deleted automatically. |
| PF-03 | The `Files` row and the `SubmittalDocument` row commit atomically — one cannot exist without the other. |
| PF-04 | Orphan files are acceptable and can be cleaned up by an admin process (out of v1 scope — see §10). |
| PF-05 | The reverse order (database first, file second) is prohibited — it would create a `SubmittalDocument` referencing a `Files` row whose `StoragePath` points at non-existent bytes. |

---

## 10. Orphan File Handling

Orphan files (bytes written to disk, but the transaction rolled back before `Files` + `SubmittalDocument` committed) are not visible to users. They consume disk space but do not affect correctness — no `Files` row references them, so `OpenReadAsync` can never serve them.

### Cleanup strategy (deferred)

- Not in v1 scope.
- Future: a periodic reconciliation job lists files in the storage root, compares against `Files.StoragePath`, and deletes unreferenced files older than N days. This is a natural fit for a future ADR-0008 revisit (background processing) once such jobs are in scope.

---

## 11. Alternative Implementations

The `IFileStorageService` contract enables alternative implementations without changing Application code. The implementation is selected at composition time (the composition root — Presentation Design §11.1 — invokes the File Storage registration extension).

### Candidate implementations

| Implementation | Use case |
|---|---|
| `LocalFileStorageService` | On-premise IIS deployment; persistent local disk |
| `BlobFileStorageService` | Azure App Service deployment; persistent cloud blob storage |
| In-memory implementation | Testing only |

### Selection mechanism

| # | Convention |
|:---:|---|
| AI-01 | The implementation is selected via a configuration setting (e.g., `FileStorage:Provider` of `Local` or `AzureBlob`) at composition time. |
| AI-02 | The Application layer is unaware of which implementation is active. |
| AI-03 | Each alternative implementation is internal in Infrastructure, registered via the File Storage registration extension method. |
| AI-04 | All implementations satisfy the same four contract methods. The `Files` table is the authoritative metadata store regardless of backend; only `StoragePath` semantics differ (local path vs. blob URL/key). |

### Deployment compatibility

| Deployment | Storage choice |
|---|---|
| IIS | `LocalFileStorageService` with local disk (persistent across restarts). |
| Azure App Service | Either `LocalFileStorageService` with `%HOME%\data` (persistent per instance, not shared across instances — acceptable for single-instance v1) or `BlobFileStorageService` with Azure Blob Storage (recommended for future multi-instance or reliability). |

---

*End of File Storage Design.*
