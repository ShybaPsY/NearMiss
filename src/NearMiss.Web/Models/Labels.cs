using Microsoft.AspNetCore.Mvc.Rendering;
using NearMiss.Application.Users;
using NearMiss.Domain;

namespace NearMiss.Web.Models;

/// <summary>The words people read for each code value.</summary>
public static class Labels
{
    public static string Of(IncidentType type) => type switch
    {
        IncidentType.NearMiss => "Near miss",
        IncidentType.Injury => "Injury",
        IncidentType.PropertyDamage => "Property damage",
        IncidentType.Environmental => "Environmental",
        IncidentType.UnsafeCondition => "Unsafe condition",
        _ => type.ToString(),
    };

    public static string Of(IncidentStatus status) => status switch
    {
        IncidentStatus.UnderInvestigation => "Under investigation",
        _ => status.ToString(),
    };

    public static string Of(IncidentEventKind kind) => kind switch
    {
        IncidentEventKind.InvestigationStarted => "Investigation started",
        IncidentEventKind.RootCauseRecorded => "Root cause recorded",
        IncidentEventKind.ActionAdded => "Action added",
        IncidentEventKind.ActionCompleted => "Action completed",
        IncidentEventKind.ActionCancelled => "Action cancelled",
        _ => kind.ToString(),
    };

    public static string BadgeClass(Severity severity) => severity switch
    {
        Severity.Critical => "sev sev-critical",
        Severity.High => "sev sev-high",
        Severity.Medium => "sev sev-medium",
        _ => "sev sev-low",
    };

    public static string BadgeClass(IncidentStatus status) => status switch
    {
        IncidentStatus.Reported => "status status-reported",
        IncidentStatus.UnderInvestigation => "status status-investigating",
        _ => "status status-closed",
    };

    public static IEnumerable<SelectListItem> Types() =>
        Enum.GetValues<IncidentType>().Select(t => new SelectListItem(Of(t), t.ToString()));

    public static IEnumerable<SelectListItem> Severities() =>
        Enum.GetValues<Severity>().Reverse().Select(s => new SelectListItem(s.ToString(), s.ToString()));

    public static IEnumerable<SelectListItem> Statuses() =>
        Enum.GetValues<IncidentStatus>().Select(s => new SelectListItem(Of(s), s.ToString()));

    public static IEnumerable<SelectListItem> Roles() =>
        Enum.GetValues<Role>().Select(r => new SelectListItem(r.ToString(), r.ToString()));
}
