using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Domain.Shared.Exceptions;

namespace SubmittalTracker.Infrastructure.FileStorage.Services;

/// <summary>
/// Default implementation of <see cref="IFileUploadValidator"/>.
/// Limits and whitelist are business policy per File Storage Design
/// v2.0 §2.2 C-04/C-05; hardcoded for v1, promoted to configuration in v1.1.
/// </summary>
internal sealed class FileUploadValidator : IFileUploadValidator
{
    /// <summary>Per TR-FR-033 / File Storage Design §2.2 C-05.</summary>
    public const long MaxFileSizeBytes = 100L * 1024 * 1024;

    /// <summary>Per TR-FR-033 / File Storage Design §2.2 C-04.</summary>
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".dwg", ".docx", ".xlsx", ".png", ".jpg", ".zip"
        };

    public Task ValidateAsync(
        FileUpload upload,
        CancellationToken ct = default)
    {
        if (upload.Content is null)
            throw new InvariantViolationException("File content is required.");

        if (!upload.Content.CanSeek)
            throw new InvariantViolationException(
                "Upload stream must be seekable for content verification.");

        if (string.IsNullOrWhiteSpace(upload.FileName))
            throw new InvariantViolationException("File name is required.");

        ValidateSize(upload.Content, upload.Length);       // ← was upload.SizeBytes
        ValidateExtension(upload.FileName);
        ValidateMagicBytes(upload.Content, upload.FileName);
        ValidateContentType(upload.ContentType);

        return Task.CompletedTask;
    }

    // ── Size ────────────────────────────────────────────────────────

    private static void ValidateSize(Stream content, long? declaredSizeBytes)
    {
        // Trust the declared size when provided (faster); fall back to stream
        // length when not. Either way the true size is measured during copy —
        // see LocalFileStorageService.SaveAsync.
        var size = declaredSizeBytes ?? content.Length;
        if (size > MaxFileSizeBytes)
            throw new InvariantViolationException(
                $"File exceeds the {MaxFileSizeBytes / (1024 * 1024)} MB limit.");
    }

    // ── Extension ───────────────────────────────────────────────────

    private static void ValidateExtension(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            throw new InvariantViolationException(
                $"File type '{ext}' is not allowed. " +
                $"Allowed types: {string.Join(", ", AllowedExtensions)}.");
    }

    // ── Magic bytes ─────────────────────────────────────────────────

    private static void ValidateMagicBytes(Stream content, string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        // Only three formats have unambiguous signatures we can cheaply verify.
        // ZIP-based (.docx/.xlsx/.zip) all share PK\x03\x04 and cannot be
        // distinguished by magic byte alone; DWG has multiple variants.
        if (ext is not (".pdf" or ".png" or ".jpg"))
            return;

        var originalPosition = content.Position;
        content.Position = 0;

        Span<byte> header = stackalloc byte[8];
        var read = content.Read(header);

        content.Position = originalPosition;

        var isMatch = ext switch
        {
            ".pdf" => HasPrefix(header, read, [0x25, 0x50, 0x44, 0x46]),             // %PDF
            ".png" => HasPrefix(header, read, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
            ".jpg" => HasPrefix(header, read, [0xFF, 0xD8, 0xFF]),                    // JPEG SOI
            _ => true
        };

        if (!isMatch)
            throw new InvariantViolationException(
                $"File content does not match the '{ext}' extension.");
    }

    private static bool HasPrefix(ReadOnlySpan<byte> buffer, int readLength, byte[] prefix)
    {
        if (readLength < prefix.Length) return false;
        for (var i = 0; i < prefix.Length; i++)
            if (buffer[i] != prefix[i]) return false;
        return true;
    }

    // ── Content type (defense-in-depth against XSS via served downloads) ──

    private static void ValidateContentType(string? declaredContentType)
    {
        if (string.IsNullOrWhiteSpace(declaredContentType))
            return;

        if (declaredContentType.Contains("html", StringComparison.OrdinalIgnoreCase)
            || declaredContentType.Contains("svg", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvariantViolationException(
                "HTML and SVG content are not allowed regardless of file extension.");
        }
    }
}