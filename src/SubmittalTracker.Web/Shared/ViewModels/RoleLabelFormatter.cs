using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Web.Shared.ViewModels;

public static class RoleLabelFormatter
{
    public static string Format(UserRole role) => role switch
    {
        UserRole.Submitter => "Submitter",
        UserRole.ProjectManager => "Project Manager",
        UserRole.TechnicalReviewer => "Technical Reviewer",
        UserRole.SystemAdministrator => "System Administrator",
        _ => role.ToString()
    };
}