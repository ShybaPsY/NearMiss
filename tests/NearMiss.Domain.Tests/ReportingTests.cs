using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Domain.Tests;

public class ReportingTests
{
    private static readonly DateTimeOffset Now = TestClock.Now;

    [Fact]
    public void A_new_report_starts_in_reported_status()
    {
        var incident = Incident.Report(An.Incident().Report, People.Reporter, Now);

        Assert.Equal(IncidentStatus.Reported, incident.Status);
        Assert.Equal("Forklift nearly hit a pedestrian", incident.Title);
        Assert.Equal(IncidentType.NearMiss, incident.Type);
        Assert.Equal(Severity.Medium, incident.Severity);
        Assert.Equal("Warehouse B, aisle 4", incident.Location);
        Assert.Equal(Now.AddHours(-2), incident.OccurredAt);
        Assert.Null(incident.InvestigatorId);
        Assert.Null(incident.RootCause);
    }

    [Fact]
    public void The_reporter_and_report_time_are_recorded()
    {
        var incident = Incident.Report(An.Incident().Report, People.Reporter, Now);

        Assert.Equal(People.Reporter.Id, incident.ReportedById);
        Assert.Equal(People.Reporter.Name, incident.ReportedByName);
        Assert.Equal(Now, incident.ReportedAt);
        Assert.Equal(Now, incident.UpdatedAt);
    }

    [Fact]
    public void Reporting_starts_the_history()
    {
        var incident = Incident.Report(An.Incident().Report, People.Reporter, Now);

        var entry = Assert.Single(incident.History);
        Assert.Equal(IncidentEventKind.Reported, entry.Kind);
        Assert.Equal(People.Reporter.Id, entry.ActorId);
        Assert.Equal(People.Reporter.Name, entry.ActorName);
        Assert.Equal(Now, entry.At);
        Assert.Null(entry.Detail);
    }

    [Fact]
    public void Text_fields_are_trimmed()
    {
        var report = An.Incident().Report with
        {
            Title = "  Slippery floor  ",
            Description = "\n Oil near the press \n",
            Location = " Plant 2 ",
        };

        var incident = Incident.Report(report, People.Reporter, Now);

        Assert.Equal("Slippery floor", incident.Title);
        Assert.Equal("Oil near the press", incident.Description);
        Assert.Equal("Plant 2", incident.Location);
    }

    [Theory]
    [InlineData("Title")]
    [InlineData("Description")]
    [InlineData("Location")]
    public void Title_description_and_location_are_required(string field)
    {
        var report = WithText(An.Incident().Report, field, "   ");

        var error = Assert.Throws<DomainException>(() => Incident.Report(report, People.Reporter, Now));

        Assert.Equal($"{field} is required.", error.Message);
    }

    [Theory]
    [InlineData("Title", Limits.Title)]
    [InlineData("Description", Limits.Description)]
    [InlineData("Location", Limits.Location)]
    public void Text_fields_have_a_maximum_length(string field, int limit)
    {
        var atLimit = WithText(An.Incident().Report, field, new string('a', limit));
        var overLimit = WithText(An.Incident().Report, field, new string('a', limit + 1));

        Incident.Report(atLimit, People.Reporter, Now);
        var error = Assert.Throws<DomainException>(() => Incident.Report(overLimit, People.Reporter, Now));

        Assert.Equal($"{field} must be at most {limit} characters.", error.Message);
    }

    [Fact]
    public void An_incident_cannot_have_happened_in_the_future()
    {
        var report = An.Incident().OccurredAt(Now.AddMinutes(1)).Report;

        var error = Assert.Throws<DomainException>(() => Incident.Report(report, People.Reporter, Now));

        Assert.Equal("The incident cannot have happened in the future.", error.Message);
    }

    [Fact]
    public void The_time_of_the_incident_is_kept_in_utc()
    {
        var local = new DateTimeOffset(2026, 3, 9, 22, 15, 0, TimeSpan.FromHours(-3));

        var incident = Incident.Report(An.Incident().OccurredAt(local).Report, People.Reporter, Now);

        Assert.Equal(TimeSpan.Zero, incident.OccurredAt.Offset);
        Assert.Equal(local, incident.OccurredAt);
    }

    [Fact]
    public void An_incident_can_be_reported_the_moment_it_happens()
    {
        var incident = Incident.Report(An.Incident().OccurredAt(Now).Report, People.Reporter, Now);

        Assert.Equal(Now, incident.OccurredAt);
    }

    [Fact]
    public void The_severity_must_be_a_known_value()
    {
        var report = An.Incident().Report with { Severity = (Severity)99 };

        var error = Assert.Throws<DomainException>(() => Incident.Report(report, People.Reporter, Now));

        Assert.Equal("Unknown severity.", error.Message);
    }

    [Fact]
    public void The_type_must_be_a_known_value()
    {
        var report = An.Incident().Report with { Type = (IncidentType)99 };

        var error = Assert.Throws<DomainException>(() => Incident.Report(report, People.Reporter, Now));

        Assert.Equal("Unknown incident type.", error.Message);
    }

    [Theory]
    [InlineData(Severity.Critical, 1)]
    [InlineData(Severity.High, 3)]
    [InlineData(Severity.Medium, 7)]
    [InlineData(Severity.Low, 14)]
    public void The_investigation_deadline_depends_on_the_severity(Severity severity, int days)
    {
        var incident = An.Incident().WithSeverity(severity).Build();

        Assert.Equal(TimeSpan.FromDays(days), Incident.InvestigationWindowFor(severity));
        Assert.Equal(Now.AddDays(days), incident.InvestigationDueAt);
    }

    [Fact]
    public void There_is_no_investigation_window_for_an_unknown_severity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Incident.InvestigationWindowFor((Severity)99));
    }

    private static IncidentReport WithText(IncidentReport report, string field, string value) => field switch
    {
        "Title" => report with { Title = value },
        "Description" => report with { Description = value },
        "Location" => report with { Location = value },
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };
}
