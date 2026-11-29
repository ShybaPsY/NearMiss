using Microsoft.EntityFrameworkCore;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Infrastructure.Incidents;

internal sealed class IncidentQueries(NearMissDbContext db, TimeProvider time) : IIncidentQueries
{
    /// <summary>Upper bound for one CSV export, so a huge result cannot exhaust the server.</summary>
    internal const int ExportLimit = 10_000;

    private readonly NearMissDbContext _db = db;
    private readonly TimeProvider _time = time;

    public async Task<PagedList<IncidentListItem>> SearchAsync(
        IncidentSearch search, CurrentUser user, CancellationToken cancellationToken)
    {
        search = search.Normalize();
        var now = _time.GetUtcNow();
        var matches = Filter(Visible(user), search, now);

        var total = await matches.CountAsync(cancellationToken);
        var items = await Project(Sort(matches, search.Sort), now)
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedList<IncidentListItem>(items, search.Page, search.PageSize, total);
    }

    public async Task<IReadOnlyList<IncidentListItem>> ExportAsync(
        IncidentSearch search, CurrentUser user, CancellationToken cancellationToken)
    {
        search = search.Normalize();
        var now = _time.GetUtcNow();
        return await Project(Sort(Filter(Visible(user), search, now), search.Sort), now)
            .Take(ExportLimit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssignedAction>> OpenActionsAssignedToAsync(
        string userId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        return await _db.CorrectiveActions.AsNoTracking()
            .Where(a => a.AssigneeId == userId && a.Status == ActionStatus.Open)
            .Join(_db.Incidents, a => a.IncidentId, i => i.Id, (a, i) => new { Action = a, IncidentTitle = i.Title })
            .OrderBy(x => x.Action.DueDate).ThenBy(x => x.Action.IncidentId).ThenBy(x => x.Action.Number)
            .Select(x => new AssignedAction(
                x.Action.Id,
                x.Action.IncidentId,
                x.IncidentTitle,
                x.Action.Number,
                x.Action.Description,
                x.Action.DueDate,
                x.Action.DueDate < today))
            .ToListAsync(cancellationToken);
    }

    public async Task<Dashboard> DashboardAsync(CurrentUser user, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var monthAgo = now.AddDays(-30);
        var visible = Visible(user);

        var open = await visible
            .Where(i => i.Status != IncidentStatus.Closed)
            .GroupBy(i => i.Severity)
            .Select(g => new { Severity = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Severity, g => g.Count, cancellationToken);

        return new Dashboard(
            Enum.GetValues<Severity>().ToDictionary(s => s, s => open.GetValueOrDefault(s)),
            await visible.CountAsync(i => i.RootCause == null && i.InvestigationDueAt < now, cancellationToken),
            await visible.SelectMany(i => i.Actions)
                .CountAsync(a => a.Status == ActionStatus.Open && a.DueDate < today, cancellationToken),
            await visible.CountAsync(i => i.ReportedAt >= monthAgo, cancellationToken),
            await _db.CorrectiveActions
                .CountAsync(a => a.AssigneeId == user.Id && a.Status == ActionStatus.Open, cancellationToken),
            await Project(visible.OrderByDescending(i => i.ReportedAt).ThenByDescending(i => i.Id), now)
                .Take(5)
                .ToListAsync(cancellationToken));
    }

    /// <summary>Managers see every incident; everyone else sees what they reported.</summary>
    private IQueryable<Incident> Visible(CurrentUser user)
    {
        var incidents = _db.Incidents.AsNoTracking();
        return user.IsManager ? incidents : incidents.Where(i => i.ReportedById == user.Id);
    }

    private static IQueryable<Incident> Filter(IQueryable<Incident> incidents, IncidentSearch search, DateTimeOffset now)
    {
        if (search.Status is { } status)
        {
            incidents = incidents.Where(i => i.Status == status);
        }

        if (search.Severity is { } severity)
        {
            incidents = incidents.Where(i => i.Severity == severity);
        }

        if (search.Type is { } type)
        {
            incidents = incidents.Where(i => i.Type == type);
        }

        if (search.Text is { } text)
        {
            var pattern = "%" + EscapeLike(text) + "%";
            incidents = incidents.Where(i =>
                EF.Functions.ILike(i.Title, pattern, @"\") || EF.Functions.ILike(i.Location, pattern, @"\"));
        }

        if (search.From is { } from)
        {
            var start = StartOfDay(from);
            incidents = incidents.Where(i => i.OccurredAt >= start);
        }

        if (search.To is { } to)
        {
            var end = StartOfDay(to.AddDays(1));
            incidents = incidents.Where(i => i.OccurredAt < end);
        }

        if (search.OverdueOnly)
        {
            incidents = incidents.Where(i => i.RootCause == null && i.InvestigationDueAt < now);
        }

        return incidents;
    }

    private static IQueryable<Incident> Sort(IQueryable<Incident> incidents, IncidentSort sort) => sort switch
    {
        IncidentSort.Oldest => incidents.OrderBy(i => i.OccurredAt).ThenBy(i => i.Id),
        IncidentSort.Severity => incidents.OrderByDescending(i => i.Severity)
            .ThenByDescending(i => i.OccurredAt).ThenByDescending(i => i.Id),
        _ => incidents.OrderByDescending(i => i.OccurredAt).ThenByDescending(i => i.Id),
    };

    private static IQueryable<IncidentListItem> Project(IQueryable<Incident> incidents, DateTimeOffset now) =>
        incidents.Select(i => new IncidentListItem(
            i.Id,
            i.Title,
            i.Type,
            i.Severity,
            i.Status,
            i.Location,
            i.OccurredAt,
            i.ReportedAt,
            i.ReportedByName,
            i.InvestigatorName,
            i.RootCause == null && i.InvestigationDueAt < now,
            i.Actions.Count(a => a.Status == ActionStatus.Open)));

    private static DateTimeOffset StartOfDay(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    /// <summary>Makes % and _ typed by the user match themselves instead of acting as wildcards.</summary>
    private static string EscapeLike(string text) =>
        text.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}
