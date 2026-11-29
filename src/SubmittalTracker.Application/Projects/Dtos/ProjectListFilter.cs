using SubmittalTracker.Domain.Projects.Enums;

namespace SubmittalTracker.Application.Projects.Dtos;

public sealed record ProjectListFilter
{
    public ProjectStatus? Status { get; init; }
    public Guid? MemberUserId { get; init; }
    public string? SearchTerm { get; init; }
}