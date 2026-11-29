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

    public Task<int> ReportAsync(IncidentReport report, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task StartInvestigationAsync(
        int incidentId, string investigatorId, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task RecordRootCauseAsync(
        int incidentId, string rootCause, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Guid> AddActionAsync(
        int incidentId, NewAction action, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CompleteActionAsync(
        int incidentId, Guid actionId, string notes, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CancelActionAsync(
        int incidentId, Guid actionId, string reason, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CloseAsync(int incidentId, string summary, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task ReopenAsync(int incidentId, string reason, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IncidentDetails> GetDetailsAsync(int incidentId, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
