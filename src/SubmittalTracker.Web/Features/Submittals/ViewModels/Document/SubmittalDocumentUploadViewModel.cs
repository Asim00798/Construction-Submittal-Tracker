using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SubmittalTracker.Web.Features.Submittals.ViewModels.Document;

public sealed class SubmittalDocumentUploadViewModel
{
    [Required]
    [Display(Name = "File")]
    public IFormFile File { get; set; } = null!;

    [StringLength(500)]
    [Display(Name = "Description (optional)")]
    public string? Description { get; set; }
}