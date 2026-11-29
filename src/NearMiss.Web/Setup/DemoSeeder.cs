using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Web.Setup;

/// <summary>
/// Demo data: five sample people and ten incidents in every state (some overdue), all created
/// through the domain so they follow the same rules as real data.
/// </summary>
public sealed class DemoSeeder(
    AccountSeeder accounts,
    NearMissDbContext db,
    WorkspaceScope workspace,
    IIncidentRepository incidents,
    TimeProvider time,
    IOptions<DemoOptions> options,
    ILogger<DemoSeeder> logger)
{
    private readonly AccountSeeder _accounts = accounts;
    private readonly NearMissDbContext _db = db;
    private readonly WorkspaceScope _workspace = workspace;
    private readonly IIncidentRepository _incidents = incidents;
    private readonly TimeProvider _time = time;
    private readonly DemoOptions _options = options.Value;
    private readonly ILogger<DemoSeeder> _logger = logger;

    /// <summary>Deletes everything in the shared sample space and creates the sample people and incidents again.</summary>
    public async Task ResetSampleAsync(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Incident rows take their actions and history with them (ON DELETE CASCADE).
        await _db.Incidents.IgnoreQueryFilters()
            .Where(i => EF.Property<Guid>(i, "WorkspaceId") == Workspace.SampleId)
            .ExecuteDeleteAsync(cancellationToken);
        // The sample addresses are reserved for the demo: an account using one elsewhere (for example
        // from before workspaces existed) is removed too, or the sample people could not be created.
        var reserved = AccountSeeder.DemoPeople.Select(p => p.Email.ToUpperInvariant()).ToList();
        await _db.Users
            .Where(u => u.WorkspaceId == Workspace.SampleId || reserved.Contains(u.NormalizedEmail!))
            .ExecuteDeleteAsync(cancellationToken);
        if (!await _db.Workspaces.AnyAsync(w => w.Id == Workspace.SampleId, cancellationToken))
        {
            _db.Workspaces.Add(new Workspace
            {
                Id = Workspace.SampleId,
                Name = "Shared sample space",
                Kind = WorkspaceKind.Sample,
                CreatedAt = now,
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        var people = (await _accounts.CreateSamplePeopleAsync(_options.Password))
            .ToDictionary(u => u.DisplayName, u => new Actor(u.Id, u.DisplayName));
        var cast = new Cast(
            people["Ada Admin"], people["Sam Supervisor"], people["Sofia Supervisor"], people["Rita Reporter"], people["Walter Worker"]);
        var count = await AddIncidentsAsync(Workspace.SampleId, cast, now, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation("Reset the sample space: {People} people, {Incidents} incidents", people.Count, count);
    }

    /// <summary>
    /// Copies the sample incidents into a new test space, with four colleagues nobody can sign in as,
    /// so its owner has something to work with straight away.
    /// </summary>
    public async Task AddSampleIncidentsAsync(Guid workspaceId, Actor owner, CancellationToken cancellationToken)
    {
        var suffix = workspaceId.ToString("N")[^12..];
        async Task<Actor> Colleague(string first, string name, Role role)
        {
            var user = await _accounts.CreateColleagueAsync($"{first}.{suffix}@sample.nearmiss.demo", name, role, workspaceId);
            return new Actor(user.Id, user.DisplayName);
        }

        var cast = new Cast(
            owner,
            await Colleague("sam", "Sam Supervisor", Role.Supervisor),
            await Colleague("sofia", "Sofia Supervisor", Role.Supervisor),
            await Colleague("rita", "Rita Reporter", Role.Reporter),
            await Colleague("walter", "Walter Worker", Role.Reporter));
        await AddIncidentsAsync(workspaceId, cast, _time.GetUtcNow(), cancellationToken);
    }

    /// <summary>Deletes the private test spaces whose time is up, with their people and incidents.</summary>
    public Task<int> DeleteExpiredSpacesAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        _db.Workspaces
            .Where(w => w.Kind == WorkspaceKind.Private && w.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

    private async Task<int> AddIncidentsAsync(Guid workspaceId, Cast cast, DateTimeOffset now, CancellationToken cancellationToken)
    {
        using var inWorkspace = _workspace.Use(workspaceId);
        var count = 0;
        foreach (var incident in Incidents(now, cast))
        {
            _incidents.Add(incident);
            count++;
        }

        await _incidents.SaveChangesAsync(cancellationToken);
        return count;
    }

    private static IEnumerable<Incident> Incidents(DateTimeOffset now, Cast c)
    {
        DateTimeOffset Ago(double days) => now.AddDays(-days);
        DateOnly Day(int fromToday) => DateOnly.FromDateTime(now.UtcDateTime).AddDays(fromToday);
        Incident Report(string title, string description, IncidentType type, Severity severity, string location, Actor by, double daysAgo) =>
            Incident.Report(new IncidentReport(title, description, type, severity, location, Ago(daysAgo + 0.05)), by, Ago(daysAgo));

        var forklift = Report(
            "Forklift reversed into the pedestrian walkway",
            "Forklift FL-07 reversed out of aisle 4 into the marked walkway while a picker was crossing. The picker stepped back in time.",
            IncidentType.NearMiss, Severity.High, "Warehouse B, aisle 4", c.Rita, 12);
        forklift.StartInvestigation(c.Sam, c.Sam, Ago(11.8));
        forklift.RecordRootCause(
            "The driver could not see the walkway from the aisle end, and the reversing alarm on FL-07 had been muted.",
            c.Sam, Ago(10));
        var mirror = forklift.AddCorrectiveAction("Install a convex mirror at the end of aisle 4", c.Walter, Day(-5), c.Sam, Ago(10));
        forklift.AddCorrectiveAction("Repair the reversing alarm on forklift FL-07", c.Walter, Day(-2), c.Sam, Ago(9.9));
        forklift.CompleteAction(mirror.Id, "Mirror installed and the angle checked with two drivers.", c.Walter, Ago(6));
        yield return forklift;

        yield return Report(
            "Oil leak next to hydraulic press 3",
            "A pool of hydraulic oil about one metre wide under press 3, spreading towards the walkway.",
            IncidentType.Environmental, Severity.Medium, "Plant 1, press line", c.Walter, 9);

        var glove = Report(
            "Hand cut on a sheet metal edge",
            "An operator cut the back of the hand while lifting a blank from the stack. First aid on site; no lost time.",
            IncidentType.Injury, Severity.High, "Plant 1, stamping cell", c.Rita, 20);
        glove.StartInvestigation(c.Sofia, c.Sam, Ago(19.5));
        glove.RecordRootCause("The crew wore cut level A2 gloves; handling sheet blanks needs level A4.", c.Sofia, Ago(17));
        var gloves = glove.AddCorrectiveAction("Issue A4 cut-resistant gloves to the stamping crew", c.Sam, Day(-12), c.Sofia, Ago(17));
        glove.CompleteAction(gloves.Id, "Gloves issued to all three shifts; glove check added to the shift start list.", c.Sam, Ago(13));
        glove.Close("A4 gloves in use; checked at every shift start.", c.Sofia, Ago(10));
        yield return glove;

        yield return Report(
            "Emergency exit blocked by pallets",
            "Two wrapped pallets stored in front of emergency exit E3 in the packing hall.",
            IncidentType.UnsafeCondition, Severity.Critical, "Packing hall, exit E3", c.Walter, 0.15);

        var pallet = Report(
            "Pallet fell from racking level 3",
            "A pallet of boxed parts slid off level 3 of rack A12 during a put-away. Nobody was in the aisle.",
            IncidentType.PropertyDamage, Severity.High, "Warehouse A, rack A12", c.Rita, 5);
        pallet.StartInvestigation(c.Sam, c.Sam, Ago(4.5));
        yield return pallet;

        yield return Report(
            "Chemical smell in the lab corridor",
            "A strong solvent smell in the corridor outside lab 2 for about twenty minutes.",
            IncidentType.Environmental, Severity.Medium, "R&D building, lab corridor", c.Rita, 2);

        var handrail = Report(
            "Loose handrail on the mezzanine stairs",
            "The handrail moves about two centimetres when leaned on.",
            IncidentType.UnsafeCondition, Severity.Low, "Warehouse B, mezzanine stairs", c.Walter, 30);
        handrail.StartInvestigation(c.Sofia, c.Sofia, Ago(29));
        handrail.RecordRootCause("The bolts had worked loose and the stairs were not on any inspection schedule.", c.Sofia, Ago(28));
        var checklist = handrail.AddCorrectiveAction("Add stairs and handrails to the monthly inspection checklist", c.Rita, Day(-26), c.Sofia, Ago(28));
        handrail.CompleteAction(checklist.Id, "Added to the checklist; bolts tightened during the first round.", c.Rita, Ago(27));
        handrail.Close("Fixed, and stairs are now inspected monthly.", c.Sofia, Ago(25));
        yield return handrail;

        var dock = Report(
            "Van reversed close to a person at the loading dock",
            "A delivery van reversed towards dock 2 while a team member was guiding another vehicle behind it.",
            IncidentType.NearMiss, Severity.Medium, "Loading dock 2", c.Walter, 1);
        dock.StartInvestigation(c.Sofia, c.Sam, Ago(0.9));
        dock.RecordRootCause("There is no marked zone keeping people away from reversing vehicles at dock 2.", c.Sofia, Ago(0.5));
        dock.AddCorrectiveAction("Paint a pedestrian exclusion zone at dock 2", c.Walter, Day(6), c.Sofia, Ago(0.5));
        yield return dock;

        var canteen = Report(
            "Slip on a wet floor at the canteen entrance",
            "A visitor slipped on the freshly mopped floor and bruised a knee.",
            IncidentType.Injury, Severity.Low, "Canteen entrance", c.Rita, 40);
        canteen.StartInvestigation(c.Sam, c.Sam, Ago(39));
        canteen.RecordRootCause("The floor is mopped during the shift change, when most people walk through, without signs.", c.Sam, Ago(38));
        var buckets = canteen.AddCorrectiveAction("Buy new mop buckets", c.Walter, Day(-30), c.Sam, Ago(38));
        var schedule = canteen.AddCorrectiveAction("Move mopping to after the shift change and use wet floor signs", c.Rita, Day(-31), c.Sam, Ago(38));
        canteen.CancelAction(buckets.Id, "The buckets were not part of the cause.", c.Sam, Ago(37));
        canteen.CompleteAction(schedule.Id, "Cleaning contractor informed; signs placed at both doors.", c.Rita, Ago(33));
        canteen.Close("Mopping moved and signs in use.", c.Sam, Ago(32));
        canteen.Reopen("Another slip on the same spot; the signs were not used that day.", c.Sam, Ago(3));
        yield return canteen;

        var panel = Report(
            "Electrical panel left open",
            "Panel P2-14 in the electrical room was found open with live parts exposed.",
            IncidentType.UnsafeCondition, Severity.High, "Plant 2, electrical room", c.Walter, 4);
        panel.StartInvestigation(c.Sam, c.Ada, Ago(3.8));
        panel.RecordRootCause("The panel latch is broken, so the door swings open on its own.", c.Sam, Ago(3));
        panel.AddCorrectiveAction("Replace the latch on panel P2-14", c.Sam, Day(1), c.Sam, Ago(3));
        yield return panel;
    }

    private sealed record Cast(Actor Ada, Actor Sam, Actor Sofia, Actor Rita, Actor Walter);
}
