using SubmittalTracker.Application.Projects.Dtos;
using SubmittalTracker.Domain.Projects.Enums;
using SubmittalTracker.Web.Shared.ViewModels.Pagination;

namespace SubmittalTracker.Web.Features.Projects.List.ViewModels;

public sealed class ProjectListViewModel
{
    public string? SearchTerm { get; init; }
    public ProjectStatus? StatusFilter { get; init; }
    public PagedListViewModel<ProjectListItemViewModel> Pager { get; init; } = null!;
}