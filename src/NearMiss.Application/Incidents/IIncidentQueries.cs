using NearMiss.Application.Users;
using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

/// <summary>
/// Read-only views for lists and the dashboard, answered straight from the database.
/// Reporters only see incidents they reported; managers see all.
/// </summary>
public interface IIncidentQueries
{
    Task<PagedList<IncidentListItem>> SearchAsync(IncidentSearch search, CurrentUser user, CancellationToken cancellationToken);

    /// <summary>Every match of the search (no paging), for the CSV export.</summary>
    Task<IReadOnlyList<IncidentListItem>> ExportAsync(IncidentSearch search, CurrentUser user, CancellationToken cancellationToken);

    Task<IReadOnlyList<AssignedAction>> OpenActionsAssignedToAsync(string userId, CancellationToken cancellationToken);

    Task<Dashboard> DashboardAsync(CurrentUser user, CancellationToken cancellationToken);
}

public sealed record IncidentListItem(
    int Id,
    string Title,
    IncidentType Type,
    Severity Severity,
    IncidentStatus Status,
    string Location,
    DateTimeOffset OccurredAt,
    DateTimeOffset ReportedAt,
    string ReportedByName,
    string? InvestigatorName,
    bool InvestigationOverdue,
    int OpenActions);

public sealed record AssignedAction(
    Guid ActionId,
    int IncidentId,
    string IncidentTitle,
    int Number,
    string Description,
    DateOnly DueDate,
    bool Overdue);

public sealed record Dashboard(
    IReadOnlyDictionary<Severity, int> OpenBySeverity,
    int OverdueInvestigations,
    int OverdueActions,
    int ReportedLast30Days,
    int MyOpenActions,
    IReadOnlyList<IncidentListItem> Recent);
