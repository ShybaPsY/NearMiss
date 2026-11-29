using System.Net;
using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Web;

[Collection(WebCollection.Name)]
public sealed class IncidentPagesTests(WebFixture web) : IAsyncLifetime
{
    public Task InitializeAsync() => web.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task An_employee_reports_an_incident()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var form = await browser.GetAsync("/incidents/new");

        var page = await browser.SubmitAsync(form, "#report-form", new()
        {
            ["Title"] = "Forklift nearly hit a pedestrian",
            ["Description"] = "A forklift reversed out of aisle 4 while a picker was crossing.",
            ["Type"] = "NearMiss",
            ["Severity"] = "High",
            ["Location"] = "Warehouse B, aisle 4",
            ["OccurredAt"] = "2026-03-10T07:30",
        });

        Assert.Equal("/incidents/1", page.Path);
        Assert.Equal("Forklift nearly hit a pedestrian", page.TextOf("h1"));
        Assert.Equal("Reported", page.TextOf("#incident-status"));
        Assert.Contains("Incident reported.", page.TextOf(".alert-success"));
        Assert.Contains("Mar 10, 2026 07:30", page.TextOf("#occurred-at"));
    }

    [Fact]
    public async Task A_report_with_missing_fields_is_shown_again_with_the_reasons()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var form = await browser.GetAsync("/incidents/new");

        var page = await browser.SubmitAsync(form, "#report-form", new()
        {
            ["Title"] = "",
            ["Description"] = "Kept as typed",
            ["Location"] = "Plant 2",
            ["OccurredAt"] = "2026-03-10T07:30",
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("Title is required.", page.Text);
        Assert.Equal("Kept as typed", page.Document.QuerySelector("#Description")!.TextContent);
        await using var db = web.Database.CreateContext();
        Assert.Empty(db.Incidents);
    }

    [Fact]
    public async Task A_report_dated_in_the_future_is_refused_by_the_business_rule()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var form = await browser.GetAsync("/incidents/new");

        var page = await browser.SubmitAsync(form, "#report-form", new()
        {
            ["Title"] = "Time traveller",
            ["Description"] = "Happens tomorrow",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["Location"] = "Plant 2",
            ["OccurredAt"] = "2026-03-11T07:30",
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("The incident cannot have happened in the future.", page.Text);
    }

    [Fact]
    public async Task The_whole_workflow_runs_through_the_pages()
    {
        var supervisor = web.NewBrowser();
        await supervisor.SignInAsync(TestUsers.Sam);
        var worker = web.NewBrowser();
        await worker.SignInAsync(TestUsers.Walter);
        var id = await web.SeedAsync(An.Incident().WithSeverity(Severity.High).Build());

        var page = await supervisor.GetAsync($"/incidents/{id}");
        page = await supervisor.SubmitAsync(page, "#start-investigation-form", new() { ["Start.InvestigatorId"] = TestUsers.Sofia.Id });
        Assert.Equal("Under investigation", page.TextOf("#incident-status"));

        page = await supervisor.SubmitAsync(page, "#root-cause-form", new() { ["RootCause.Text"] = "No mirror at the aisle end" });
        page = await supervisor.SubmitAsync(page, "#add-action-form", new()
        {
            ["AddAction.Description"] = "Install a convex mirror",
            ["AddAction.AssigneeId"] = TestUsers.Walter.Id,
            ["AddAction.DueDate"] = "2026-03-17",
        });
        Assert.Contains("Install a convex mirror", page.TextOf("#actions"));

        var myActions = await worker.GetAsync("/actions");
        Assert.Contains("Install a convex mirror", myActions.TextOf("#my-actions"));
        myActions = await worker.SubmitAsync(myActions, ".complete-action-form", new() { ["Complete.Notes"] = "Mirror installed" });
        Assert.Contains("You have no open corrective actions.", myActions.Text);

        page = await supervisor.GetAsync($"/incidents/{id}");
        page = await supervisor.SubmitAsync(page, "#close-form", new() { ["Close.Summary"] = "Mirror installed; drivers briefed." });

        Assert.Equal("Closed", page.TextOf("#incident-status"));
        var history = page.TextOf("#history")!;
        Assert.Contains("Reported by Rita Reporter", history);
        Assert.Contains("Investigation started by Sam Supervisor", history);
        Assert.Contains("Action completed by Walter Worker", history);
        Assert.Contains("Closed by Sam Supervisor", history);
    }

    [Fact]
    public async Task A_broken_rule_is_explained_and_the_typed_text_is_kept()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        var id = await web.SeedAsync(An.Incident().UnderInvestigation().WithRootCause().WithAction().Build());
        var page = await browser.GetAsync($"/incidents/{id}");

        page = await browser.SubmitAsync(page, "#close-form", new() { ["Close.Summary"] = "My long summary" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("1 corrective action is still open.", page.TextOf("#close-form"));
        Assert.Equal("My long summary", page.Document.QuerySelector("#Close_Summary")!.TextContent);
        Assert.Equal("Under investigation", page.TextOf("#incident-status"));
    }

    [Fact]
    public async Task Reporters_see_no_workflow_forms_and_cannot_post_them()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var id = await web.SeedAsync(An.Incident().ReportedBy(People.Reporter).UnderInvestigation().WithRootCause().Build());
        var page = await browser.GetAsync($"/incidents/{id}");

        Assert.Null(page.Document.QuerySelector("#close-form"));
        var response = await browser.PostAsync(page, "#sign-out-form", $"/incidents/{id}/close", new() { ["Close.Summary"] = "Sneaky" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Someone_else_s_incident_looks_like_it_does_not_exist()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Walter);
        var id = await web.SeedAsync(An.Incident().ReportedBy(People.Reporter).Build());

        var page = await browser.GetAsync($"/incidents/{id}");

        Assert.Equal(HttpStatusCode.NotFound, page.Status);
        Assert.Contains("not found", page.Text);
    }

    [Fact]
    public async Task The_list_filters_and_exports_what_it_shows()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        await web.SeedAsync(An.Incident().WithTitle("Forklift reversing").WithSeverity(Severity.High).Build());
        await web.SeedAsync(An.Incident().WithTitle("Wet floor").WithSeverity(Severity.Low).Build());

        var page = await browser.GetAsync("/incidents?Severity=High");
        var export = await browser.Client.GetAsync("/incidents/export?Severity=High");
        var csv = await export.Content.ReadAsStringAsync();

        var rows = page.Document.QuerySelectorAll("#incidents tbody tr");
        Assert.Single(rows);
        Assert.Contains("Forklift reversing", rows[0].TextContent);
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        Assert.Equal("incidents-2026-03-10.csv", export.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.StartsWith("Id,Title,", csv);
        Assert.Contains("Forklift reversing", csv);
        Assert.DoesNotContain("Wet floor", csv);
    }

    [Fact]
    public async Task Page_links_keep_the_filters()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        for (var n = 1; n <= 25; n++)
        {
            await web.SeedAsync(An.Incident().WithTitle($"Forklift #{n}").WithSeverity(Severity.Critical)
                .WithType(IncidentType.NearMiss).OccurredAt(TestClock.Now.AddDays(-n)).Build());
        }

        var page = await browser.GetAsync(
            "/incidents?Status=Reported&Severity=Critical&Type=NearMiss&Text=fork&From=2026-01-01&To=2026-03-10"
            + "&OverdueOnly=false&Sort=Oldest&PageSize=10");

        var next = page.Document.QuerySelector("a[rel=next]")!.GetAttribute("href");
        page = await browser.GetAsync(next!);

        Assert.Equal(
            "/incidents?Status=Reported&Severity=Critical&Type=NearMiss&Text=fork&From=2026-01-01&To=2026-03-10"
            + "&Sort=Oldest&Page=2&PageSize=10",
            next);
        Assert.Equal("Page 2 of 3", page.TextOf(".pager span"));
        Assert.NotNull(page.Document.QuerySelector("a[rel=prev]"));
        Assert.Contains("Forklift #15", page.TextOf("#incidents"));
    }

    [Fact]
    public async Task A_supervisor_cancels_an_action_and_reopens_a_closed_incident()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        var id = await web.SeedAsync(An.Incident().UnderInvestigation().WithRootCause().WithAction().Build());
        var page = await browser.GetAsync($"/incidents/{id}");

        page = await browser.SubmitAsync(page, ".cancel-action-form", new() { ["Cancel.Notes"] = "Done another way" });
        Assert.Contains("Cancelled: Done another way", page.TextOf("#actions"));
        page = await browser.SubmitAsync(page, "#close-form", new() { ["Close.Summary"] = "Handled by a briefing" });
        page = await browser.SubmitAsync(page, "#reopen-form", new() { ["Reopen.Reason"] = "It happened again" });

        Assert.Equal("Under investigation", page.TextOf("#incident-status"));
        Assert.Contains("Reopened by Sam Supervisor", page.TextOf("#history"));
    }

    [Fact]
    public async Task A_refused_step_from_my_actions_goes_back_there_with_the_reason()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Walter);
        await web.SeedAsync(An.Incident().UnderInvestigation().WithAction(assignee: People.Worker).Build());
        var page = await browser.GetAsync("/actions");

        page = await browser.SubmitAsync(page, ".complete-action-form", new() { ["Complete.Notes"] = " " });

        Assert.Equal("/actions", page.Path);
        Assert.Contains("This field is required.", page.TextOf(".alert-danger"));
    }

    [Fact]
    public async Task Missing_workflow_input_is_explained_next_to_the_form()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        var id = await web.SeedAsync(An.Incident().UnderInvestigation().WithAction(assignee: People.Worker).Build());
        var page = await browser.GetAsync($"/incidents/{id}");

        page = await browser.SubmitAsync(page, ".complete-action-form", new() { ["Complete.Notes"] = "" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("This field is required.", page.TextOf("#actions"));
    }

    [Fact]
    public async Task The_dashboard_counts_open_incidents_by_severity()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        await web.SeedAsync(An.Incident().WithSeverity(Severity.Critical).Build());
        await web.SeedAsync(An.Incident().WithSeverity(Severity.Critical).Build());
        await web.SeedAsync(An.Incident().WithSeverity(Severity.Low).Build());

        var page = await browser.GetAsync("/");

        Assert.Equal("2", page.TextOf("#open-critical"));
        Assert.Equal("1", page.TextOf("#open-low"));
        Assert.Equal("0", page.TextOf("#open-high"));
    }
}
