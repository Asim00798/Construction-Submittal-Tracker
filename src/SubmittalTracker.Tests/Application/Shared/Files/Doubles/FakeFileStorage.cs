using SubmittalTracker.Application.Shared.Dtos;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;

namespace SubmittalTracker.Tests.Application.Shared.Files.Doubles;

/// <summary>
/// In-memory file storage. Stores file bytes in a dictionary keyed by
/// generated FileId. Tests seed pre-existing files via <see cref="Seed"/> or
/// inspect saved content via <see cref="Saved"/>.
/// </summary>
public sealed class FakeFileStorage : IFileStorageService
{
    private readonly Dictionary<Guid, (FileMetadataDto Metadata, byte[] Bytes)> _files = new();

    public List<Guid> Saved { get; } = new();
    public List<Guid> Deleted { get; } = new();

    public Guid Seed(string fileName, byte[]? bytes = null)
    {
        var id = Guid.NewGuid();
        _files[id] = (
            new FileMetadataDto(id, fileName, "application/pdf", bytes?.Length ?? 0, $"/fake/{id}", null, DateTimeOffset.UtcNow, null),
            bytes ?? Array.Empty<byte>());
        return id;
    }

    public async Task<Guid> SaveAsync(FileUpload upload, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await upload.Content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        var id = Guid.NewGuid();
        _files[id] = (
            new FileMetadataDto(id, upload.FileName, upload.ContentType, bytes.Length, $"/fake/{id}", upload.Description, DateTimeOffset.UtcNow, null),
            bytes);
        Saved.Add(id);
        return id;
    }

    public Task<FileMetadataDto> GetMetadataAsync(Guid fileId, CancellationToken ct = default)
        => _files.TryGetValue(fileId, out var entry)
            ? Task.FromResult(entry.Metadata)
            : throw new NotFoundException(nameof(FileMetadataDto), fileId);

    public Task<Stream> OpenReadAsync(Guid fileId, CancellationToken ct = default)
        => _files.TryGetValue(fileId, out var entry)
            ? Task.FromResult<Stream>(new MemoryStream(entry.Bytes, writable: false))
            : throw new NotFoundException(nameof(FileMetadataDto), fileId);

    public Task DeleteAsync(Guid fileId, CancellationToken ct = default)
    {
        _files.Remove(fileId);
        Deleted.Add(fileId);
        return Task.CompletedTask;
    }
}