using NearMiss.Application.Users;
using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

/// <summary>Who may see and change an incident. Kept in one place so pages and services agree.</summary>
public static class Permissions
{
    /// <summary>Managers see everything; others see what they reported or were asked to act on.</summary>
    public static bool CanView(CurrentUser user, Incident incident) =>
        user.IsManager
        || incident.ReportedById == user.Id
        || incident.Actions.Any(a => a.AssigneeId == user.Id);

    /// <summary>Running the investigation (assigning, root cause, actions, closing) is for managers.</summary>
    public static bool CanManage(CurrentUser user) => user.IsManager;

    /// <summary>An action can be completed by the person it is assigned to, or by a manager.</summary>
    public static bool CanComplete(CurrentUser user, CorrectiveAction action) =>
        user.IsManager || action.AssigneeId == user.Id;
}
