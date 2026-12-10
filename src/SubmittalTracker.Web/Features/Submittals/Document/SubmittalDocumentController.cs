using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.Document.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Document;

/// <summary>
/// Submitter-scoped actions: drafting, submission, acknowledgement, and voluntary
/// termination. Role enforcement lives in Application services; these actions only
/// gate on submittal state to avoid dispatching clearly-invalid operations.
/// </summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalDocumentController : Controller
{
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;
    private readonly ISubmittalsService _write;

    public SubmittalDocumentController(
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage,
        ISubmittalsService write)
    {
        _read = read;
        _projectRead = projectRead;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
        _write = write;
    }

    // ── Draft document management ────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocument(Guid id, SubmittalDocumentUploadViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid || model.File is null || model.File.Length == 0)
        {
            TempData["Error"] = "Select a file to upload.";
            return RedirectToAction("Details", "Submittals", new { id });
        }

        await using var stream = model.File.OpenReadStream();
        await _write.AddDraftDocumentAsync(
            id, stream, model.File.FileName, model.File.ContentType, model.Description, ct);

        TempData["Success"] = $"File '{model.File.FileName}' uploaded.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDocument(Guid id, Guid documentId, CancellationToken ct)
    {
        await _write.RemoveDraftDocumentAsync(id, documentId, ct);
        TempData["Success"] = "Document removed.";
        return RedirectToAction("Details", "Submittals", new { id });
    }

    // ── Download document ────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(Guid id, Guid documentId, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        // Admin bypass — matches Details. Without this, Admin can see document
        // entries on the Details page but cannot download them.
        if (_currentUser.Role != UserRole.SystemAdministrator
            && !await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
        {
            return NotFound();
        }

        var doc = dto.Revisions.SelectMany(r => r.Documents)
            .FirstOrDefault(d => d.DocumentId == documentId);
        if (doc == default) return NotFound();

        var meta = await _fileStorage.GetMetadataAsync(doc.FileId, ct);
        var stream = await _fileStorage.OpenReadAsync(doc.FileId, ct);
        return File(stream, meta.ContentType, meta.FileName);
    }
}