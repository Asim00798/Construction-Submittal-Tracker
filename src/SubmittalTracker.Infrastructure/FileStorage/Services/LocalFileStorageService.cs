using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Infrastructure.FileStorage.Configurations;
using SubmittalTracker.Infrastructure.FileStorage.Entities;
using SubmittalTracker.Infrastructure.Persistence.Context;
using System.Security;

namespace SubmittalTracker.Infrastructure.FileStorage.Services;

/// <summary>
/// Local filesystem implementation of <see cref="IFileStorageService"/>.
/// Writes bytes to <see cref="FileStorageOptions.RootPath"/> and stages a
/// <see cref="StoredFile"/> row in the scoped DbContext. The caller commits via
/// <see cref="IUnitOfWork"/> so the file metadata row and the referencing
/// domain entity (e.g., SubmittalDocument) commit atomically.
/// <para>
/// Content-type allowlisting, size limits, and magic-byte validation are the
/// Application layer's responsibility (File Storage Design §7 UF-01). This
/// service assumes the caller has already validated the upload.
/// </para>
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly SubmittalTrackerDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IClock _clock;
    private readonly FileStorageOptions _options;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(
        SubmittalTrackerDbContext context,
        ICurrentUserService currentUser,
        IClock clock,
        IOptions<FileStorageOptions> options,
        ILogger<LocalFileStorageService> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _clock = clock;
        _options = options.Value;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.RootPath))
            throw new InvalidOperationException(
                "FileStorage:RootPath must be configured.");

        // Normalize + verify root exists. Fail fast at startup if misconfigured.
        Directory.CreateDirectory(_options.RootPath);
    }

    public async Task<Guid> SaveAsync(
        FileUpload upload,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(upload);
        if (string.IsNullOrWhiteSpace(upload.FileName))
            throw new ArgumentException("File name is required.", nameof(upload.FileName));

        var fileId = Guid.NewGuid();
        var storagePath = BuildStoragePath(fileId, upload.FileName);
        var fullPath = Path.Combine(_options.RootPath, storagePath);

        // Write bytes to disk BEFORE staging the metadata row (File Storage Design PF-01).
        // If the caller's transaction rolls back, this becomes an orphan file — accepted
        // per PF-02 and cleaned up by a future process (File Storage Design §10).
        long sizeBytes;
        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await upload.Content.CopyToAsync(output, ct);
            sizeBytes = output.Length;
        }

        var storedFile = new StoredFile(
            fileId,
            upload.FileName,
            upload.ContentType,
            sizeBytes,
            storagePath,
            upload.Description,
            _clock.UtcNow,
            _currentUser.UserId);

        _context.Set<StoredFile>().Add(storedFile);

        _logger.LogInformation(
            "File {FileId} ({FileName}, {SizeBytes} bytes) staged for persistence by {UserId}",
            fileId, upload.FileName, sizeBytes, _currentUser.UserId);

        return fileId;
    }

    public async Task<FileMetadataDto> GetMetadataAsync(Guid fileId, CancellationToken ct = default)
    {
        var file = await _context.Set<StoredFile>()
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FileId == fileId, ct)
            ?? throw new NotFoundException(nameof(StoredFile), fileId);

        return new FileMetadataDto(
            file.FileId,
            file.FileName,
            file.ContentType,
            file.SizeBytes,
            file.StoragePath,
            file.FileDescription,
            file.CreatedAt,
            file.CreatedByUserId);
    }

    /// <remarks>
    /// No authorization check is performed here. The caller (typically a download
    /// controller) MUST verify that the current user has access to the entity that
    /// references this file before streaming bytes to the response. See File Storage
    /// Design §8 (Download Authorization Flow). Typical pattern:
    /// <list type="number">
    ///   <item>Load the referencing entity (e.g., Submittal via <c>ISubmittalQueryService</c>).</item>
    ///   <item>Verify project membership (or SystemAdministrator bypass).</item>
    ///   <item>Call <c>OpenReadAsync</c>.</item>
    ///   <item>Stream the returned <see cref="Stream"/> to the HTTP response.</item>
    /// </list>
    /// </remarks>
    public async Task<Stream> OpenReadAsync(Guid fileId, CancellationToken ct = default)
    {
        var file = await _context.Set<StoredFile>()
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FileId == fileId, ct)
            ?? throw new NotFoundException(nameof(StoredFile), fileId);

        var fullPath = ResolveStoragePathOrThrow(file.StoragePath);

        if (!File.Exists(fullPath))
        {
            _logger.LogError(
                "Metadata for FileId {FileId} exists but bytes are missing on disk at {Path}",
                fileId, fullPath);
            throw new NotFoundException(
                $"File bytes for FileId '{fileId}' are missing from storage.");
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
    }

    public async Task DeleteAsync(Guid fileId, CancellationToken ct = default)
    {
        var file = await _context.Set<StoredFile>()
            .FirstOrDefaultAsync(f => f.FileId == fileId, ct);

        if (file is null)
        {
            // Idempotent — deleting a non-existent FileId succeeds silently.
            _logger.LogDebug("DeleteAsync: FileId {FileId} not found — treated as no-op", fileId);
            return;
        }

        // Delete bytes first (best-effort — if disk deletion fails, DB row still goes).
        try
        {
            var fullPath = ResolveStoragePathOrThrow(file.StoragePath);
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to delete file bytes for FileId {FileId} at {StoragePath}",
                fileId, file.StoragePath);
            // Continue to remove the metadata row — orphan file bytes are preferable to
            // dangling metadata (File Storage Design §10).
        }

        _context.Set<StoredFile>().Remove(file);

        _logger.LogInformation("File {FileId} scheduled for deletion", fileId);
    }

    // ── Helpers ──────────────────────────────────────────────────────

    private static string BuildStoragePath(Guid fileId, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return $"{fileId:N}{extension}";
    }

    /// <summary>
    /// Resolves a stored relative path to an absolute path and validates that it
    /// remains under <see cref="FileStorageOptions.RootPath"/>. Guards against path
    /// traversal (File Storage Design §6 PT-02).
    /// </summary>
    private string ResolveStoragePathOrThrow(string storagePath)
    {
        var rootPath = Path.GetFullPath(_options.RootPath).TrimEnd(Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, storagePath));

        // Must be the root itself, or a descendant (root + separator prefix).
        var isInRoot = fullPath == rootPath
            || fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        if (!isInRoot)
        {
            _logger.LogError(
                "Path traversal attempt detected. StoragePath '{StoragePath}' resolved outside root.",
                storagePath);
            throw new SecurityException("Storage path is outside the configured root.");
        }

        return fullPath;
    }
}