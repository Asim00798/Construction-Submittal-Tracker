using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubmittalTracker.Application.Projects.Contracts;
using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Application.Shared.Files.Dtos;
using SubmittalTracker.Application.Submittals.Contracts;
using SubmittalTracker.Application.Submittals.Dtos;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Submittals.Enums;
using SubmittalTracker.Web.Features.Submittals.Submit.ViewModels;
using SubmittalTracker.Web.Shared.ViewModels.Navigation;

namespace SubmittalTracker.Web.Features.Submittals.Submit;

/// <summary>Submitter-scoped: submit initial revision (Draft) and subsequent revisions (RevisionRequired).</summary>
[Authorize(Policy = "Submitter")]
public sealed class SubmittalSubmitController : Controller
{
    private readonly ISubmittalsService _write;
    private readonly ISubmittalQueryService _read;
    private readonly IProjectQueryService _projectRead;
    private readonly ICurrentUserService _currentUser;

    public SubmittalSubmitController(
        ISubmittalsService write,
        ISubmittalQueryService read,
        IProjectQueryService projectRead,
        ICurrentUserService currentUser)
    {
        _write = write;
        _read = read;
        _projectRead = projectRead;
        _currentUser = currentUser;
    }

    // ── GET: render initial-submission form (Draft only) ──────────

    [HttpGet]
    [ActionName("SubmitInitial")]
    public async Task<IActionResult> GetSubmitInitial(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal in Draft status, or short-circuit.
        var (submittal, currentRevision, shortCircuit) = await ResolveAuthorizedInStatusAsync(
            id, SubmittalStatus.Draft, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Verify at least one document is attached, or short-circuit with error.
        if (RejectIfNoDocuments(id, currentRevision) is { } noDocumentsResult) return noDocumentsResult;

        // Step 3 — Load the project's default review period.
        var project = await _projectRead.GetByIdAsync(submittal!.ProjectId, ct);

        // Step 4 — Render the initial-submission form.
        return RenderSubmitInitialForm(submittal!, currentRevision!, project);
    }

    // ── POST: submit initial revision ──────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitInitial(Guid id, CancellationToken ct)
    {
        // Step 1 — Persist the submission via the Application service.
        var result = await _write.SubmitInitialRevisionAsync(id, ct);

        // Step 2 — Confirm and redirect.
        return RedirectToSubmittalDetailsWithSuccess(id,
            $"Revision 1 submitted. Return-By date: {result.ReturnByDate:yyyy-MM-dd}.");
    }

    // ── GET: render subsequent-submission form (RevisionRequired) ──

    [HttpGet]
    public async Task<IActionResult> SubmitRevision(Guid id, CancellationToken ct)
    {
        // Step 1 — Authorize access and resolve the submittal in RevisionRequired status.
        var (submittal, _, shortCircuit) = await ResolveAuthorizedInStatusAsync(
            id, SubmittalStatus.RevisionRequired, ct);
        if (shortCircuit is { } shortCircuitResult) return shortCircuitResult;

        // Step 2 — Load the project's default review period and compute the next revision number.
        var project = await _projectRead.GetByIdAsync(submittal!.ProjectId, ct);
        var nextRevisionNumber = ComputeNextRevisionNumber(submittal);

        // Step 3 — Render the subsequent-submission form.
        return RenderSubmitRevisionForm(submittal, nextRevisionNumber, project);
    }

    // ── POST: submit subsequent revision ──────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRevision(Guid id, SubmittalSubmitRevisionViewModel model, CancellationToken ct)
    {
        // Step 1 — Reject missing files and re-render the form with errors.
        if (await ReRenderOnMissingFilesAsync(id, model, ct) is { } filesError) return filesError;

        // Step 2 — Build upload stream list, submit, and dispose streams on completion.
        var result = await SubmitWithUploadStreamsAsync(id, model, ct);

        // Step 3 — Confirm and redirect.
        return RedirectToSubmittalDetailsWithSuccess(id,
            $"Revision {result.RevisionNumber} submitted. Return-By date: {result.ReturnByDate:yyyy-MM-dd}.");
    }

    // ── Helpers — shared resolution ────────────────────────────────

    /// <summary>
    /// Shared step 1 of both GET actions — resolves the submittal and its current
    /// revision, enforcing membership, existence, and required status. Status
    /// mismatch redirects to Details (workflow-state mismatch, not 404).
    /// </summary>
    private async Task<(
        SubmittalDetailsDto? Submittal,
        RevisionSummaryDto? CurrentRevision,
        IActionResult? ShortCircuit)> ResolveAuthorizedInStatusAsync(
        Guid id, SubmittalStatus requiredStatus, CancellationToken ct)
    {
        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return (null, null, NotFound());

        if (!await _projectRead.IsMemberAsync(dto.ProjectId, _currentUser.UserId!.Value, ct))
            return (null, null, NotFound());

        if (dto.Status != requiredStatus)
            return (null, null, RedirectToSubmittalDetails(id));

        var currentRevision = dto.Revisions.FirstOrDefault(r => r.RevisionId == dto.CurrentRevisionId);
        return (dto, currentRevision, null);
    }

    // ── Helpers — SubmitInitial ────────────────────────────────────

    /// <summary>
    /// Step 2 of GET SubmitInitial — short-circuits when the Draft revision has no
    /// documents attached (STATE-008 — cannot submit without at least one document).
    /// </summary>
    private IActionResult? RejectIfNoDocuments(Guid id, RevisionSummaryDto? currentRevision)
    {
        if (currentRevision is not null && currentRevision.Documents.Count > 0) return null;

        return RedirectToSubmittalDetailsWithError(id, "Upload at least one document before submitting.");
    }

    /// <summary>
    /// Step 4 of GET SubmitInitial — renders the form with document count and the
    /// project's default review period (fallback 14 days if the project load failed).
    /// </summary>
    private IActionResult RenderSubmitInitialForm(
        SubmittalDetailsDto submittal,
        RevisionSummaryDto currentRevision,
        ProjectDetailsDto? project)
    {
        return View(new SubmittalSubmitInitialViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            DocumentCount = currentRevision.Documents.Count,
            ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14,
            Breadcrumbs = BuildSubmitBreadcrumbs(submittal, "Submit")
        });
    }

    // ── Helpers — SubmitRevision ───────────────────────────────────

    /// <summary>
    /// Step 2 of GET SubmitRevision — computes the next revision number from the
    /// highest existing revision + 1. For an initial-only submittal, this yields 2.
    /// </summary>
    private static int ComputeNextRevisionNumber(SubmittalDetailsDto submittal)
        => (submittal.Revisions.Max(r => (int?)r.RevisionNumber) ?? 0) + 1;

    /// <summary>
    /// Step 1 of POST SubmitRevision — re-renders the form with errors when the
    /// user submitted no files.
    /// </summary>
    private async Task<IActionResult?> ReRenderOnMissingFilesAsync(
        Guid id, SubmittalSubmitRevisionViewModel model, CancellationToken ct)
    {
        if (model.Files is not null && model.Files.Count > 0) return null;

        ModelState.AddModelError(nameof(model.Files), "Select at least one file.");

        var dto = await _read.GetByIdAsync(id, ct);
        if (dto is null) return NotFound();

        var project = await _projectRead.GetByIdAsync(dto.ProjectId, ct);
        var nextRevisionNumber = ComputeNextRevisionNumber(dto);

        model.Number = dto.Number;
        model.Title = dto.Title;
        model.NextRevisionNumber = nextRevisionNumber;
        model.ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14;
        model.Breadcrumbs = BuildSubmitBreadcrumbs(dto, $"Submit revision {nextRevisionNumber}");
        return View("SubmitRevision", model);
    }

    /// <summary>
    /// Step 2 of POST SubmitRevision — opens each file as a stream, submits the new
    /// revision, then disposes every stream in <c>finally</c> (even on failure).
    /// <para>
    /// <b>Stream disposal guarantee:</b> streams are opened by the controller and
    /// passed to the Application service, which reads them synchronously. The
    /// <c>finally</c> block ensures no file handle leaks if the Application service
    /// throws mid-upload.
    /// </para>
    /// </summary>
    private async Task<SubmitRevisionResult> SubmitWithUploadStreamsAsync(
        Guid id, SubmittalSubmitRevisionViewModel model, CancellationToken ct)
    {
        var uploads = new List<FileUpload>(model.Files!.Count);
        try
        {
            foreach (var file in model.Files)
            {
                uploads.Add(new FileUpload(
                    file.OpenReadStream(),
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    model.Description));
            }

            return await _write.SubmitNewRevisionAsync(id, uploads, ct);
        }
        finally
        {
            foreach (var upload in uploads) upload.Content.Dispose();
        }
    }

    /// <summary>
    /// Step 3 of GET SubmitRevision — renders the form with the computed next
    /// revision number and the project's default review period.
    /// </summary>
    private IActionResult RenderSubmitRevisionForm(
        SubmittalDetailsDto submittal,
        int nextRevisionNumber,
        ProjectDetailsDto? project)
    {
        return View(new SubmittalSubmitRevisionViewModel
        {
            SubmittalId = submittal.SubmittalId,
            Number = submittal.Number,
            Title = submittal.Title,
            NextRevisionNumber = nextRevisionNumber,
            ProjectDefaultReviewPeriodDays = project?.DefaultReviewPeriodDays ?? 14,
            Breadcrumbs = BuildSubmitBreadcrumbs(submittal, $"Submit revision {nextRevisionNumber}")
        });
    }

    // ── Helpers — breadcrumbs and redirects ───────────────────────

    private static IReadOnlyList<BreadcrumbItem> BuildSubmitBreadcrumbs(
        SubmittalDetailsDto submittal, string currentStep)
    {
        return new[]
        {
            BreadcrumbItem.Link("Submittals", "/Submittals"),
            BreadcrumbItem.Link(submittal.Number, $"/Submittals/Details/{submittal.SubmittalId}"),
            BreadcrumbItem.Current(currentStep)
        };
    }

    private IActionResult RedirectToSubmittalDetails(Guid id)
        => RedirectToAction("Details", "SubmittalsDetails", new { id });

    private IActionResult RedirectToSubmittalDetailsWithError(Guid id, string errorMessage)
    {
        TempData["Error"] = errorMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }

    private IActionResult RedirectToSubmittalDetailsWithSuccess(Guid id, string successMessage)
    {
        TempData["Success"] = successMessage;
        return RedirectToAction("Details", "SubmittalsDetails", new { id });
    }
}