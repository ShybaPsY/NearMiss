using NearMiss.Domain;

namespace NearMiss.Testing;

/// <summary>Entry point for test data: <c>An.Incident().WithSeverity(Severity.High).UnderInvestigation().Build()</c>.</summary>
public static class An
{
    public static IncidentBuilder Incident() => new();
}

/// <summary>
/// Builds incidents through the real domain methods, so every test object
/// went through the same rules as production data.
/// </summary>
public sealed class IncidentBuilder
{
    private readonly List<Action<Incident>> _steps = [];
    private string _title = "Forklift nearly hit a pedestrian";
    private IncidentType _type = IncidentType.NearMiss;
    private Severity _severity = Severity.Medium;
    private DateTimeOffset _occurredAt = TestClock.Now.AddHours(-2);
    private Actor _reporter = People.Reporter;

    public IncidentReport Report => new(
        _title,
        "A forklift reversed out of aisle 4 while a picker was crossing.",
        _type,
        _severity,
        "Warehouse B, aisle 4",
        _occurredAt);

    public IncidentBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public IncidentBuilder WithType(IncidentType type)
    {
        _type = type;
        return this;
    }

    public IncidentBuilder WithSeverity(Severity severity)
    {
        _severity = severity;
        return this;
    }

    public IncidentBuilder OccurredAt(DateTimeOffset occurredAt)
    {
        _occurredAt = occurredAt;
        return this;
    }

    public IncidentBuilder ReportedBy(Actor reporter)
    {
        _reporter = reporter;
        return this;
    }

    public IncidentBuilder UnderInvestigation(Actor? investigator = null)
    {
        _steps.Add(i => i.StartInvestigation(investigator ?? People.Supervisor, People.Supervisor, TestClock.Now));
        return this;
    }

    public IncidentBuilder WithRootCause(string rootCause = "No mirror at the end of the aisle")
    {
        _steps.Add(i => i.RecordRootCause(rootCause, People.Supervisor, TestClock.Now));
        return this;
    }

    public IncidentBuilder Then(Action<Incident> step)
    {
        _steps.Add(step);
        return this;
    }

    public Incident Build()
    {
        var incident = Incident.Report(Report, _reporter, TestClock.Now);
        foreach (var step in _steps)
        {
            step(incident);
        }

        return incident;
    }
}
