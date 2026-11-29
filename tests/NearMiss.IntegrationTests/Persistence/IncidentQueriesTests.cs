using Microsoft.Extensions.Time.Testing;
using NearMiss.Application.Incidents;
using NearMiss.Domain;
using NearMiss.Infrastructure.Incidents;
using NearMiss.IntegrationTests.Infrastructure;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class IncidentQueriesTests(PostgresFixture db) : IAsyncLifetime
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly FakeTimeProvider _time = new(TestClock.Now);

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Reporters_see_only_what_they_reported_and_managers_see_everything()
    {
        await SeedAsync(
            An.Incident().ReportedBy(People.Reporter).Build(),
            An.Incident().ReportedBy(People.Reporter).Build(),
            An.Incident().ReportedBy(People.Worker).Build());

        Assert.Equal(2, (await SearchAsync(new IncidentSearch(), SignedIn.Reporter)).TotalCount);
        Assert.Equal(1, (await SearchAsync(new IncidentSearch(), SignedIn.Worker)).TotalCount);
        Assert.Equal(3, (await SearchAsync(new IncidentSearch(), SignedIn.Supervisor)).TotalCount);
    }

    [Fact]
    public async Task The_list_shows_the_main_facts_of_each_incident()
    {
        var incident = An.Incident().WithTitle("Pallet fell").WithSeverity(Severity.High).UnderInvestigation()
            .WithAction().WithAction().WithAction(ActionStatus.Completed).Build();
        await SeedAsync(incident);

        var item = Assert.Single((await SearchAsync(new IncidentSearch(), SignedIn.Supervisor)).Items);

        Assert.Equal(new IncidentListItem(
            incident.Id,
            "Pallet fell",
            IncidentType.NearMiss,
            Severity.High,
            IncidentStatus.UnderInvestigation,
            incident.Location,
            incident.OccurredAt,
            incident.ReportedAt,
            People.Reporter.Name,
            People.Supervisor.Name,
            InvestigationOverdue: false,
            OpenActions: 2), item);
    }

    [Fact]
    public async Task The_list_filters_by_status_severity_and_type()
    {
        await SeedAsync(
            An.Incident().WithTitle("match").WithSeverity(Severity.High).WithType(IncidentType.Injury).UnderInvestigation().Build(),
            An.Incident().WithTitle("wrong status").WithSeverity(Severity.High).WithType(IncidentType.Injury).Build(),
            An.Incident().WithTitle("wrong severity").WithSeverity(Severity.Low).WithType(IncidentType.Injury).UnderInvestigation().Build(),
            An.Incident().WithTitle("wrong type").WithSeverity(Severity.High).WithType(IncidentType.NearMiss).UnderInvestigation().Build());

        var page = await SearchAsync(
            new IncidentSearch { Status = IncidentStatus.UnderInvestigation, Severity = Severity.High, Type = IncidentType.Injury },
            SignedIn.Supervisor);

        Assert.Equal(["match"], page.Items.Select(i => i.Title));
    }

    [Theory]
    [InlineData("FORKLIFT", "Forklift reversing")]
    [InlineData("loading dock", "Spill")]
    [InlineData("%", "100% blocked exit")]
    [InlineData("_", "Cable_on_floor")]
    public async Task The_text_matches_title_or_location_ignoring_case_and_wildcards(string text, string expected)
    {
        await SeedAsync(
            An.Incident().WithTitle("Forklift reversing").Build(),
            Incident.Report(An.Incident().WithTitle("Spill").Report with { Location = "Loading Dock 3" }, People.Reporter, TestClock.Now),
            An.Incident().WithTitle("100% blocked exit").Build(),
            An.Incident().WithTitle("Cable_on_floor").Build());

        var page = await SearchAsync(new IncidentSearch { Text = text }, SignedIn.Supervisor);

        Assert.Equal([expected], page.Items.Select(i => i.Title));
    }

    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("x'); DROP TABLE \"Incidents\"; --")]
    public async Task Search_text_is_treated_as_data_not_as_sql(string text)
    {
        await SeedAsync(An.Incident().WithTitle("Forklift reversing").Build());

        var page = await SearchAsync(new IncidentSearch { Text = text }, SignedIn.Supervisor);

        Assert.Empty(page.Items);
        Assert.Equal(1, (await SearchAsync(new IncidentSearch(), SignedIn.Supervisor)).TotalCount);
    }

    [Fact]
    public async Task The_date_range_covers_whole_days()
    {
        await SeedAsync(
            An.Incident().WithTitle("before").OccurredAt(new DateTimeOffset(2026, 3, 1, 23, 59, 0, TimeSpan.Zero)).Build(),
            An.Incident().WithTitle("first minute").OccurredAt(new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero)).Build(),
            An.Incident().WithTitle("last minute").OccurredAt(new DateTimeOffset(2026, 3, 3, 23, 59, 0, TimeSpan.Zero)).Build(),
            An.Incident().WithTitle("after").OccurredAt(new DateTimeOffset(2026, 3, 4, 0, 0, 0, TimeSpan.Zero)).Build());

        var page = await SearchAsync(
            new IncidentSearch { From = new DateOnly(2026, 3, 2), To = new DateOnly(2026, 3, 3), Sort = IncidentSort.Oldest },
            SignedIn.Supervisor);

        Assert.Equal(["first minute", "last minute"], page.Items.Select(i => i.Title));
    }

    [Fact]
    public async Task Overdue_only_keeps_investigations_past_their_deadline()
    {
        await SeedAsync(
            An.Incident().WithTitle("late").WithSeverity(Severity.Critical).Build(),
            An.Incident().WithTitle("still in time").WithSeverity(Severity.Low).Build(),
            An.Incident().WithTitle("root cause known").WithSeverity(Severity.Critical).UnderInvestigation().WithRootCause().Build());
        _time.Advance(TimeSpan.FromDays(2));

        var page = await SearchAsync(new IncidentSearch { OverdueOnly = true }, SignedIn.Supervisor);

        var item = Assert.Single(page.Items);
        Assert.Equal("late", item.Title);
        Assert.True(item.InvestigationOverdue);
    }

    [Fact]
    public async Task The_list_can_be_sorted()
    {
        await SeedAsync(
            An.Incident().WithTitle("medium, oldest").WithSeverity(Severity.Medium).OccurredAt(TestClock.Now.AddDays(-3)).Build(),
            An.Incident().WithTitle("critical").WithSeverity(Severity.Critical).OccurredAt(TestClock.Now.AddDays(-2)).Build(),
            An.Incident().WithTitle("low, newest").WithSeverity(Severity.Low).OccurredAt(TestClock.Now.AddDays(-1)).Build());

        async Task<string[]> Titles(IncidentSort sort) =>
            [.. (await SearchAsync(new IncidentSearch { Sort = sort }, SignedIn.Supervisor)).Items.Select(i => i.Title)];

        Assert.Equal(["low, newest", "critical", "medium, oldest"], await Titles(IncidentSort.Newest));
        Assert.Equal(["medium, oldest", "critical", "low, newest"], await Titles(IncidentSort.Oldest));
        Assert.Equal(["critical", "medium, oldest", "low, newest"], await Titles(IncidentSort.Severity));
    }

    [Fact]
    public async Task The_list_is_split_into_pages()
    {
        await SeedAsync([.. Enumerable.Range(1, 25).Select(n => An.Incident().WithTitle($"#{n}").Build())]);

        var page = await SearchAsync(new IncidentSearch { Page = 2, PageSize = 10 }, SignedIn.Supervisor);

        Assert.Equal(25, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal([.. Enumerable.Range(6, 10).Reverse().Select(n => $"#{n}")], page.Items.Select(i => i.Title));
    }

    [Fact]
    public async Task The_export_returns_every_match_without_paging()
    {
        await SeedAsync([.. Enumerable.Range(1, 25).Select(_ => An.Incident().Build())]);
        await using var context = db.CreateContext();

        var all = await new IncidentQueries(context, _time).ExportAsync(
            new IncidentSearch { Page = 2, PageSize = 10 }, SignedIn.Supervisor, Ct);

        Assert.Equal(25, all.Count);
    }

    [Fact]
    public async Task A_person_sees_their_open_actions_soonest_first()
    {
        var incident = An.Incident().WithTitle("Pallet fell").UnderInvestigation()
            .WithAction(description: "Later", assignee: People.Worker, dueDate: TestClock.Today.AddDays(9))
            .WithAction(description: "Sooner", assignee: People.Worker, dueDate: TestClock.Today.AddDays(1))
            .WithAction(ActionStatus.Completed, "Done already", People.Worker)
            .WithAction(description: "Someone else's", assignee: People.Reporter)
            .Build();
        await SeedAsync(incident);
        _time.Advance(TimeSpan.FromDays(2));
        await using var context = db.CreateContext();

        var actions = await new IncidentQueries(context, _time).OpenActionsAssignedToAsync(People.Worker.Id, Ct);

        Assert.Equal(
            [
                new AssignedAction(incident.Actions[1].Id, incident.Id, "Pallet fell", 2, "Sooner", TestClock.Today.AddDays(1), Overdue: true),
                new AssignedAction(incident.Actions[0].Id, incident.Id, "Pallet fell", 1, "Later", TestClock.Today.AddDays(9), Overdue: false),
            ],
            actions);
    }

    [Fact]
    public async Task The_dashboard_counts_what_needs_attention()
    {
        await SeedAsync(
            An.Incident().WithSeverity(Severity.Critical).Build(),
            An.Incident().WithSeverity(Severity.Critical).UnderInvestigation()
                .WithAction(assignee: People.Supervisor, dueDate: TestClock.Today.AddDays(1)).Build(),
            An.Incident().WithSeverity(Severity.Low).Build(),
            An.Incident().WithSeverity(Severity.Medium).UnderInvestigation().WithRootCause().Closed().Build(),
            Incident.Report(An.Incident().WithSeverity(Severity.High).Report with { OccurredAt = TestClock.Now.AddDays(35) },
                People.Worker, TestClock.Now.AddDays(35)));
        _time.Advance(TimeSpan.FromDays(40));
        await using var context = db.CreateContext();

        var dashboard = await new IncidentQueries(context, _time).DashboardAsync(SignedIn.Supervisor, Ct);

        Assert.Equal(2, dashboard.OpenBySeverity[Severity.Critical]);
        Assert.Equal(1, dashboard.OpenBySeverity[Severity.High]);
        Assert.Equal(0, dashboard.OpenBySeverity[Severity.Medium]);
        Assert.Equal(1, dashboard.OpenBySeverity[Severity.Low]);
        Assert.Equal(4, dashboard.OverdueInvestigations);
        Assert.Equal(1, dashboard.OverdueActions);
        Assert.Equal(1, dashboard.ReportedLast30Days);
        Assert.Equal(1, dashboard.MyOpenActions);
        Assert.Equal(5, dashboard.Recent.Count);
        Assert.Equal(Severity.High, dashboard.Recent[0].Severity);
    }

    [Fact]
    public async Task A_reporter_dashboard_counts_only_their_reports()
    {
        await SeedAsync(
            An.Incident().ReportedBy(People.Reporter).Build(),
            An.Incident().ReportedBy(People.Worker).Build());
        await using var context = db.CreateContext();

        var dashboard = await new IncidentQueries(context, _time).DashboardAsync(SignedIn.Reporter, Ct);

        Assert.Equal(1, dashboard.OpenBySeverity.Values.Sum());
        Assert.Single(dashboard.Recent);
    }

    private async Task<PagedList<IncidentListItem>> SearchAsync(IncidentSearch search, Application.Users.CurrentUser user)
    {
        await using var context = db.CreateContext();
        return await new IncidentQueries(context, _time).SearchAsync(search, user, Ct);
    }

    private async Task SeedAsync(params Incident[] incidents)
    {
        await using var context = db.CreateContext();
        var repository = new IncidentRepository(context);
        foreach (var incident in incidents)
        {
            repository.Add(incident);
            await repository.SaveChangesAsync(Ct);
        }
    }
}
