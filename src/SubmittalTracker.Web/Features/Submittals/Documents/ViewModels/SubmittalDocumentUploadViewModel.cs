using System.ComponentModel.DataAnnotations;

namespace SubmittalTracker.Web.Features.Submittals.Documents.ViewModels;

public sealed class SubmittalDocumentUploadViewModel
{
    public Guid SubmittalId { get; set; }

    [Required(ErrorMessage = "Please select a file.")]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }

    [StringLength(500)]
    [Display(Name = "Description (optional)")]
    public string? Description { get; set; }

    // Display context — set by GET, not posted back.
    public string SubmittalNumber { get; set; } = string.Empty;
    public string SubmittalTitle { get; set; } = string.Empty;
}