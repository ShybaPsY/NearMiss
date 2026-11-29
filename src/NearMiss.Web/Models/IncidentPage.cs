using NearMiss.Application.Incidents;
using NearMiss.Application.Users;

namespace NearMiss.Web.Models;

/// <summary>The incident page: the incident and the forms for the steps the user may take.</summary>
public sealed class IncidentPage
{
    public required IncidentDetails Incident { get; init; }

    public IReadOnlyList<UserSummary> Investigators { get; init; } = [];

    public IReadOnlyList<UserSummary> Assignees { get; init; } = [];

    public StartInvestigationForm Start { get; set; } = new();

    public RootCauseForm RootCause { get; set; } = new();

    public AddActionForm AddAction { get; set; } = new();

    public CloseForm Close { get; set; } = new();

    public ReopenForm Reopen { get; set; } = new();

    public ActionNoteForm Complete { get; set; } = new();

    public ActionNoteForm Cancel { get; set; } = new();

    /// <summary>The action whose complete or cancel form failed, so only that one shows the error.</summary>
    public Guid? FailedActionId { get; set; }
}

public sealed record IncidentListPage(IncidentSearch Search, PagedList<IncidentListItem> Results);
