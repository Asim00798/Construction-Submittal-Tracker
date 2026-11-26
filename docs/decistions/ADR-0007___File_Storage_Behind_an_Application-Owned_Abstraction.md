# ADR-0007: File Storage Behind an Application-Owned Abstraction

**Status:** Accepted  
**Date:** 2026-11-12  
**Decision type:** Architecture  
**Scope:** How file storage is accessed, where the storage contract lives, and what the default implementation is  
**Related:** ADR-0001, ADR-0003

**Decision drivers:**

- Application must not reference filesystem or cloud-storage types (extends ADR-0001's framework-free rule to file I/O).

- The storage backend must be swappable without touching Application code (local disk in v1, cloud storage later).

- Application-level use cases (upload, download, delete) must be testable without a filesystem.

- Files must be stored outside the web root and served only through authorized controller actions.

## Context

Submittals carry technical documents — shop drawings, product data, samples. Each revision has one or more attached files. The files must be:

- Stored somewhere durably.

- Identified by a reference that can be persisted in the SubmittalDocuments table.

- Retrieved by an authorized controller action when a user downloads a document.

- Deleted when the associated revision is discarded (rarely).

The immediate decision is **how Application code interacts with file storage.** ADR-0003 established that Application does not reference persistence types (DbContext, DbSet). The same principle applies to file I/O: Application should not reference System.IO.File, Azure.Storage.Blobs, Amazon.S3, or any storage-specific type.

A second decision is **where the default storage lives in v1** — local filesystem, database blobs, or an external service. This ADR picks the default; alternatives are captured for future evaluation.

## Decision

**File storage is accessed through an abstraction owned by the Application layer, implemented in the Infrastructure layer. The default implementation stores files on the local filesystem.**

Five rules:

1.  **A file-storage contract is defined in Application** (in the Common module). It exposes three operations: save a file, open a file for reading, delete a file. Operations use Stream for content; they return an opaque reference (FileReference) carrying filename, content type, size, and storage path.

2.  **Storage paths are opaque to Application.** Application receives a FileReference from SaveAsync and passes its storage path back to OpenReadAsync or DeleteAsync. Application does not construct, parse, or interpret storage paths.

3.  **Validation is Application's responsibility, not the storage contract's.** Content-type allowlisting and size limits are enforced by Application before calling the storage contract. The storage contract assumes the caller has already validated. This keeps the contract focused on storage mechanics and lets the validation rules evolve independently.

4.  **The default implementation stores files on the local filesystem**, under a configured root outside the web root, using server-generated names with the original extension preserved.

5.  **Files are never served as static content.** Downloads go through an authorized controller action that loads the file through the contract and streams it to the response. IIS / [ASP.NET](https://asp.net/) Core static file middleware does not have access to the storage root.

The concrete contract shape is in Application Design; the implementation is in File Storage Design.

**Rejected variants:** direct filesystem access in Application (couples Application to System.IO); direct cloud-storage access in Application (couples Application to a specific provider); storing file bytes in SQL Server VARBINARY(MAX) (bloats the database and couples storage to the persistence engine); serving files as static content (bypasses authorization).

## Alternatives Considered

**Direct filesystem access in Application**

Application services call File.WriteAllBytesAsync(path, data) and File.ReadAllBytesAsync(path) directly, using a path from configuration.

**Not chosen.** Two problems:

- **Coupling to** System.IO**.** Application would reference the filesystem as a specific implementation of "storage," rather than as a concept. Migrating to cloud storage later would require changing every Application service that saves or opens a file. ADR-0003 rejected direct DbContext usage in Application for the same reason; the same principle applies here.

- **Path handling leaks into Application.** Application would construct paths, normalize them, and guard against traversal — concerns that belong to storage implementation, not to business logic. Application-level code would need to know that ../ is dangerous and that the storage root is a thing.

The direct approach is quick for a small script or a proof-of-concept. It is not the shape a domain-driven application should adopt for a capability that has a clear boundary.

**Direct cloud-storage access in Application**

Application services reference Azure.Storage.Blobs or Amazon.S3 and save/read files directly.

**Not chosen.** Same coupling reasoning as direct filesystem access, with an added dimension: the specific cloud provider becomes an Application-layer dependency. Even if v1 uses local disk, the shape of the code would make a later cloud migration require touching Application services. The abstraction's purpose is to keep storage as a *concept* (a place to put files and take them back) rather than as a *provider* (Azure, AWS, local disk).

**Store file bytes in SQL Server**

Extend SubmittalDocuments with a VARBINARY(MAX) column for file content. Files are stored alongside their metadata in the same row.

**Not chosen.** Three costs:

- **Database bloat.** The files accepted by the design are up to 100 MB each, with multiple attachments per revision and multiple revisions per submittal. Storing them in SQL Server expands database size by orders of magnitude compared to a schema-only database. Backups, replication, and query performance all degrade proportionally.

- **Coupled backup and restore.** File storage and database would be backed up together — convenient for consistency, but it means a restore of one restores both, and a failure of either compromises both. Storage and persistence have different backup cadences and different recovery characteristics; coupling them limits operational flexibility.

- **Not the shape the abstraction should take.** The decision to abstract file storage is only useful if the abstraction can support different storage backends. Choosing SQL Server as the backend from day one would make the abstraction's swap capability a theoretical claim rather than an exercised one.

For small files (\< 1 MB) and small volumes, SQL Server blobs are a legitimate choice. They are not appropriate for 100 MB technical documents at this scale.

**No abstraction — Infrastructure exposes a concrete file-storage class**

Infrastructure implements a concrete LocalFileStorageService class with no interface. Application references the concrete type.

**Not chosen.** This is a variant that nominally "puts file storage in Infrastructure" but inverts the dependency — Application references an Infrastructure type, violating the layering rule from ADR-0001. It is a common misreading of Clean Architecture: "put it in Infrastructure" without understanding that Infrastructure is *implemented against* Application's contracts. The interface must live in Application so that Application does not reference Infrastructure.

**Serve files as static content from a public folder**

Place uploaded files in wwwroot/uploads/ and serve them via the [ASP.NET](https://asp.net/) Core static file middleware.

**Not chosen.** Three problems:

- **Bypasses authorization.** Static file middleware serves any file in the folder to any authenticated (or anonymous) request. There is no per-file access check. Authorization to download a submittal's document must check project membership; static serving bypasses that.

- **Public URL space.** Even with unguessable filenames, a leaked URL grants access. Files must be behind an authorization gate.

- **Couples storage to the web root.** The web root is IIS/App Service territory; coupling uploaded content to it prevents local-disk-to-cloud migration and conflicts with the "files outside the web root" constraint.

## Rationale

The abstraction follows the same reasoning as ADR-0003's repository pattern. File storage is a technical capability, not a business concept. It has a well-defined boundary (save, open, delete) that Application can express without knowing what implements it. Introducing a contract at that boundary:

- Keeps Application free of System.IO, Azure SDK, AWS SDK, and any provider-specific type.

- Makes Application-level file operations testable against a fake in-memory implementation.

- Makes the storage backend swappable — local disk in v1, cloud storage later — without touching Application services.

- Centralizes the concerns that are genuinely storage-specific: path generation, traversal protection, root configuration, backend selection.

The choice of local filesystem as the default is deliberate for v1:

- The deployment is single-instance and on-premise-friendly.

- Local disk is persistent on IIS.

- No external service credentials are required to run the application in development.

- Migration to cloud storage later is a composition-root change, not an Application change.

## Consequences

### Positive

- Application code contains no file I/O, path handling, or provider-specific types.

- File operations are testable via an in-memory implementation.

- The storage backend can be swapped by changing the composition root — no Application change required.

- Validation (allowlist, size limit) is Application's responsibility and can evolve independently of the storage mechanism.

- Files are stored outside the web root and served only through authorized controller actions.

### Negative

- The abstraction adds a layer of indirection. For a single-implementation system, this is real overhead. Mitigation: the interface is small (three methods); the cost is bounded.

- The storage path is opaque to Application, which means Application cannot optimize storage layout (sharding, partitioning) without the storage implementation exposing the capability. Mitigation: none of the current use cases require such optimization.

- The default local-disk implementation cannot be shared across multiple application instances. Mitigation: the deployment is single-instance; a multi-instance deployment would require switching to cloud blob storage (a composition-root change).

- Files saved successfully but whose database transaction later fails become orphan files. Mitigation: the ordering (file first, database second) is deliberate (see File Storage Design §8); orphan files are acceptable and can be cleaned up out-of-band; the reverse ordering would create dangling database references, which is worse.

- The abstraction does not prevent Application from constructing storage paths incorrectly if it chose to. Mitigation: Application does not construct storage paths — the contract's signature and the FileReference shape make this difficult (paths come from SaveAsync, never from user input or Application logic).

## Revisit When

- A second deployment instance is added (requires shared storage — cloud blob storage becomes the default).

- The application is deployed to a hosting environment without persistent local disk (e.g., a containerized deployment without volume mounts).

- The local disk approaches capacity limits — a policy for retention, archival, or migration to cloud storage becomes necessary.

- A regulatory requirement mandates encryption at rest, geographic storage, or a specific provider — the implementation and the contract's guarantees would need to be re-evaluated.

- Files grow substantially larger (multi-gigabyte) — the local-disk implementation and the current 100 MB validation limit would need to be reconsidered, and streaming/multipart-upload semantics would enter the contract.

- The abstraction's testability benefit is not realized — Application tests do not use the fake, and all file-related tests are integration tests against the real filesystem.

None are currently active.

## Open Questions

None.

**End of ADR-0007.**
