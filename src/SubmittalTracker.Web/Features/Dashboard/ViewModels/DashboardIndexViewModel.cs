using SubmittalTracker.Application.Dashboard.Dtos;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Web.Features.Dashboard.ViewModels;

public sealed class DashboardIndexViewModel
{
    public Guid CurrentUserId { get; init; }
    public UserRole CurrentRole { get; init; }
    public string RoleLabel { get; init; } = string.Empty;

    public static DashboardIndexViewModel From(DashboardSummaryDto dto) => new()
    {
        CurrentUserId = dto.CurrentUserId,
        CurrentRole = dto.CurrentRole,
        RoleLabel = SplitPascalCase(dto.CurrentRole.ToString())
    };

    private static string SplitPascalCase(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        var result = new System.Text.StringBuilder(value.Length + 4);
        result.Append(value[0]);
        for (var i = 1; i < value.Length; i++)
        {
            if (char.IsUpper(value[i])) result.Append(' ');
            result.Append(value[i]);
        }
        return result.ToString();
    }
}