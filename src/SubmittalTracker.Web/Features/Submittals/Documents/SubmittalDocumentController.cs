using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Shared.Files.Contracts;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Web.Features.Submittals.Documents.ViewModels;

namespace SubmittalTracker.Web.Features.Submittals.Documents;

/// <summary>
/// Document workflow slice — upload, remove, and download operations on documents
/// attached to a submittal's revisions.
/// <para>
/// Authorization is layered:
/// <list type="bullet">
///   <item>Class-level <see cref="AuthorizeAttribute"/> — any authenticated user.</item>
///   <item>Per-action <c>[Authorize(Policy = "Submitter")]</c> — tighter for upload/remove.</item>
///   <item>Per-action membership check — any project member can download.</item>
/// </list>
/// Download intentionally inherits only the class-level policy so PM, Reviewer, and
/// Admin can download files (previously blocked by a class-level Submitter policy).
/// </para>
/// </summary>
[Authorize]
[Route("submittals/{submittalId:guid}/documents")]
public sealed class SubmittalDocumentsController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projects;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _storage;

    public SubmittalDocumentsController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projects,
        ICurrentUserService currentUser,
        IFileStorageService storage)
    {
        _write = write;
        _read = read;
        _projects = projects;
        _currentUser = currentUser;
        _storage = storage;
    }

    // ── GET Upload: render form ─────────────────────────────────────

    [Authorize(Policy = "Submitter")]
    [HttpGet("upload")]
    public async Task<IActionResult> Upload(Guid submittalId, CancellationToken ct)
    {
        // Step 1 — Authorize + verify submittal is uploadable (Draft).
        var (submittal, shortCircuit) = await ResolveUploadableSubmittalAsync(submittalId, ct);
        if (shortCircuit is { } result) return result;

        // Step 2 — Render the upload form.
        return RenderUploadForm(submittal!);
    }

    // ── POST Upload: handle file ────────────────────────────────────

    [Authorize(Policy = "Submitter")]
    [HttpPost("upload")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(100L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100L * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid submittalId, SubmittalDocumentUploadViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject invalid input (missing file, oversized description).
        if (RejectInvalidModelState(model) is { } modelError) return modelError;

        // Step 2 — Authorize + verify submittal is uploadable (Draft).
        var (submittal, shortCircuit) = await ResolveUploadableSubmittalAsync(submittalId, ct);
        if (shortCircuit is { } result) return result;

        // Step 3 — Delegate upload to the Application layer.
        await UploadDocumentAsync(submittalId, model, ct);

        // Step 4 — Confirm and redirect back to the details page.
        return RedirectToDetailsWithSuccess(submittalId, "Document attached.");
    }

    // ── POST Remove ─────────────────────────────────────────────────

    [Authorize(Policy = "Submitter")]
    [HttpPost("{documentId:guid}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(
        Guid submittalId, Guid documentId, CancellationToken ct)
    {
        // Step 1 — Authorize + verify submittal is uploadable (Draft).
        var (_, shortCircuit) = await ResolveUploadableSubmittalAsync(submittalId, ct);
        if (shortCircuit is { } result) return result;

        // Step 2 — Remove the document via the Application layer.
        await _write.RemoveDraftDocumentAsync(submittalId, documentId, ct);

        // Step 3 — Confirm and redirect back to the details page.
        return RedirectToDetailsWithSuccess(submittalId, "Document removed.");
    }

    // ── GET Download ────────────────────────────────────────────────

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> Download(
        Guid submittalId, Guid documentId, CancellationToken ct)
    {
        // Step 1 — Authorize + resolve the submittal (any project member or Admin).
        var (submittal, shortCircuit) = await ResolveReadableSubmittalAsync(submittalId, ct);
        if (shortCircuit is { } result) return result;

        // Step 2 — Locate the document's FileId within the submittal.
        var fileId = FindDocumentFileId(submittal!, documentId);
        if (fileId is null) return NotFound();

        // Step 3 — Load metadata + open the stream.
        var metadata = await _storage.GetMetadataAsync(fileId.Value, ct);
        var stream = await _storage.OpenReadAsync(fileId.Value, ct);

        // Step 4 — Stream as attachment (Content-Disposition: attachment).
        return File(stream, metadata.ContentType, metadata.FileName);
    }

    // ── Helpers ─────────────────────────────────────────────────────
    //
    // Short-circuit contract: helpers return (null, null) on success
    // (pipeline continues), or (null, IActionResult) on failure (pipeline
    // short-circuits with that result).

    /// <summary>
    /// Resolves the submittal for an upload/remove operation. Enforces three
    /// preconditions in order: (1) membership, (2) existence, (3) Draft status.
    /// Non-members and non-existent submittals both return 404 to avoid leaking
    /// existence. A submittal that is not in Draft redirects to Details with an
    /// error flash — this is a workflow state mismatch, not an authorization
    /// failure, per Presentation Design §4.3.
    /// </summary>
    private async Task<(SubmittalDetailsDto? Submittal, IActionResult? ShortCircuit)> ResolveUploadableSubmittalAsync(
        Guid submittalId, CancellationToken ct)
    {
        var (submittal, readError) = await ResolveReadableSubmittalAsync(submittalId, ct);
        if (readError is { } result) return (null, result);

        if (submittal!.Status != SubmittalStatus.Draft)
        {
            return (null, RedirectToDetailsWithError(
                submittalId,
                "Only draft submittals can have documents attached or removed."));
        }

        return (submittal, null);
    }

    /// <summary>
    /// Resolves the submittal for a read/download operation. Non-members and
    /// non-existent submittals both return 404; System Administrators bypass
    /// membership per ADR-0005.
    /// </summary>
    private async Task<(SubmittalDetailsDto? Submittal, IActionResult? ShortCircuit)> ResolveReadableSubmittalAsync(
        Guid submittalId, CancellationToken ct)
    {
        if (!await CanReadSubmittalAsync(submittalId, ct))
            return (null, NotFound());

        var dto = await _read.GetByIdAsync(submittalId, ct);
        return dto is null
            ? (null, NotFound())
            : (dto, null);
    }

    /// <summary>
    /// Membership check per ADR-0005: System Administrators bypass; all other
    /// roles must be members of the submittal's project.
    /// </summary>
    private async Task<bool> CanReadSubmittalAsync(Guid submittalId, CancellationToken ct)
    {
        var submittal = await _read.GetByIdAsync(submittalId, ct);
        if (submittal is null) return false;

        if (_currentUser.Role == UserRole.SystemAdministrator) return true;
        return await _projects.IsMemberAsync(
            submittal.ProjectId, _currentUser.UserId!.Value, ct);
    }

    /// <summary>Renders the upload form pre-populated with submittal context.</summary>
    private IActionResult RenderUploadForm(SubmittalDetailsDto submittal)
    {
        return View(new SubmittalDocumentUploadViewModel
        {
            SubmittalId = submittal.SubmittalId,
            SubmittalNumber = submittal.Number,
            SubmittalTitle = submittal.Title
        });
    }

    /// <summary>Re-renders the form with validation errors when ModelState is invalid.</summary>
    private IActionResult? RejectInvalidModelState(SubmittalDocumentUploadViewModel model)
        => ModelState.IsValid ? null : View(model);

    /// <summary>
    /// Delegates the upload to the Application service. The stream from
    /// <see cref="IFormFile"/> is passed to the storage capability and disposed
    /// after the call completes.
    /// </summary>
    private async Task UploadDocumentAsync(
        Guid submittalId, SubmittalDocumentUploadViewModel model, CancellationToken ct)
    {
        await using var stream = model.File!.OpenReadStream();

        var upload = new FileUpload(
            Content: stream,
            FileName: model.File.FileName,
            ContentType: model.File.ContentType,
            Length: model.File.Length,
            Description: model.Description);

        await _write.AddDraftDocumentAsync(submittalId, upload, ct);
    }

    /// <summary>
    /// Searches all revisions for a document matching <paramref name="documentId"/>
    /// and returns its <c>FileId</c>. Returns null when the document is not part of
    /// this submittal (tampered ID, or document from a different submittal).
    /// </summary>
    private static Guid? FindDocumentFileId(SubmittalDetailsDto submittal, Guid documentId)
    {
        foreach (var revision in submittal.Revisions)
            foreach (var doc in revision.Documents)
                if (doc.DocumentId == documentId)
                    return doc.FileId;
        return null;
    }

    /// <summary>Sets a success flash and redirects to the submittal details page.</summary>
    private IActionResult RedirectToDetailsWithSuccess(Guid submittalId, string message)
    {
        TempData["Success"] = message;
        return RedirectToAction("Details", "SubmittalsDetails", new { id = submittalId });
    }

    /// <summary>Sets an error flash and redirects to the submittal details page.</summary>
    private IActionResult RedirectToDetailsWithError(Guid submittalId, string message)
    {
        TempData["Error"] = message;
        return RedirectToAction("Details", "SubmittalsDetails", new { id = submittalId });
    }
}