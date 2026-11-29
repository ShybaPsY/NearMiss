using NearMiss.Application.Users;
using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

/// <summary>
/// The use cases that change incidents. Each one loads the incident, checks the user's
/// permission, applies the domain rule and saves; nothing is saved when a rule fails.
/// </summary>
public sealed class IncidentService(IIncidentRepository incidents, IUserDirectory users, TimeProvider time)
{
    private readonly IIncidentRepository _incidents = incidents;
    private readonly IUserDirectory _users = users;
    private readonly TimeProvider _time = time;

    private DateTimeOffset Now => _time.GetUtcNow();

    public async Task<int> ReportAsync(IncidentReport report, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = Incident.Report(report, user.AsActor(), Now);
        _incidents.Add(incident);
        await _incidents.SaveChangesAsync(cancellationToken);
        return incident.Id;
    }

    public async Task StartInvestigationAsync(
        int incidentId, string investigatorId, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        var investigator = await _users.FindAsync(investigatorId, cancellationToken)
            ?? throw new DomainException("Investigator not found.");
        if (!investigator.IsManager)
        {
            throw new DomainException("The investigator must be a supervisor or an admin.");
        }

        incident.StartInvestigation(investigator.AsActor(), user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordRootCauseAsync(
        int incidentId, string rootCause, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        incident.RecordRootCause(rootCause, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> AddActionAsync(
        int incidentId, NewAction action, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        var assignee = await _users.FindAsync(action.AssigneeId, cancellationToken)
            ?? throw new DomainException("Assignee not found.");

        var added = incident.AddCorrectiveAction(action.Description, assignee.AsActor(), action.DueDate, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
        return added.Id;
    }

    public async Task CompleteActionAsync(
        int incidentId, Guid actionId, string notes, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(incidentId, cancellationToken);
        var action = incident.Actions.FirstOrDefault(a => a.Id == actionId)
            ?? throw new NotFoundException("Corrective action not found.");
        if (!Permissions.CanComplete(user, action))
        {
            throw new ForbiddenException();
        }

        incident.CompleteAction(actionId, notes, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelActionAsync(
        int incidentId, Guid actionId, string reason, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        incident.CancelAction(actionId, reason, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task CloseAsync(int incidentId, string summary, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        incident.Close(summary, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task ReopenAsync(int incidentId, string reason, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadForManagerAsync(incidentId, user, cancellationToken);
        incident.Reopen(reason, user.AsActor(), Now);
        await _incidents.SaveChangesAsync(cancellationToken);
    }

    public async Task<IncidentDetails> GetDetailsAsync(int incidentId, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(incidentId, cancellationToken);
        if (!Permissions.CanView(user, incident))
        {
            // Not "forbidden": people who cannot see an incident should not learn that it exists.
            throw NotFound(incidentId);
        }

        var now = Now;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var manager = Permissions.CanManage(user);
        var investigating = incident.Status == IncidentStatus.UnderInvestigation;

        return new IncidentDetails(
            incident.Id,
            incident.Title,
            incident.Description,
            incident.Type,
            incident.Severity,
            incident.Location,
            incident.OccurredAt,
            incident.ReportedAt,
            incident.ReportedByName,
            incident.Status,
            incident.InvestigationDueAt,
            incident.IsInvestigationOverdue(now),
            incident.InvestigatorName,
            incident.RootCause,
            incident.ClosedAt,
            incident.ClosingSummary,
            [.. incident.Actions.OrderBy(a => a.Number).Select(a => new ActionDetails(
                a.Id,
                a.Number,
                a.Description,
                a.AssigneeName,
                a.DueDate,
                a.Status,
                a.IsOverdue(today),
                a.CompletedAt,
                a.CompletionNotes,
                a.CancellationReason,
                CanComplete: investigating && a.Status == ActionStatus.Open && Permissions.CanComplete(user, a),
                CanCancel: investigating && a.Status == ActionStatus.Open && manager))],
            [.. incident.History.OrderBy(e => e.Sequence).Select(e => new HistoryEntry(
                e.Sequence, e.Kind, e.ActorName, e.At, e.Detail))],
            new AllowedSteps(
                StartInvestigation: manager && incident.Status == IncidentStatus.Reported,
                RecordRootCause: manager && investigating,
                AddAction: manager && investigating,
                Close: manager && investigating,
                Reopen: manager && incident.Status == IncidentStatus.Closed));
    }

    private static NotFoundException NotFound(int incidentId) => new($"Incident {incidentId} not found.");

    private async Task<Incident> LoadAsync(int incidentId, CancellationToken cancellationToken) =>
        await _incidents.FindAsync(incidentId, cancellationToken) ?? throw NotFound(incidentId);

    private async Task<Incident> LoadForManagerAsync(int incidentId, CurrentUser user, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(incidentId, cancellationToken);
        return Permissions.CanManage(user) ? incident : throw new ForbiddenException();
    }
}
