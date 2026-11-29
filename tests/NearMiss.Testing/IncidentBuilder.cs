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

    /// <summary>Adds a corrective action and, when asked, completes or cancels it.</summary>
    public IncidentBuilder WithAction(
        ActionStatus status = ActionStatus.Open,
        string description = "Install a convex mirror at the aisle end",
        Actor? assignee = null,
        DateOnly? dueDate = null)
    {
        _steps.Add(i =>
        {
            var action = i.AddCorrectiveAction(
                description, assignee ?? People.Worker, dueDate ?? TestClock.Today.AddDays(7), People.Supervisor, TestClock.Now);
            if (status == ActionStatus.Completed)
            {
                i.CompleteAction(action.Id, "Mirror installed and checked", People.Worker, TestClock.Now);
            }
            else if (status == ActionStatus.Cancelled)
            {
                i.CancelAction(action.Id, "Replaced by a better action", People.Supervisor, TestClock.Now);
            }
        });
        return this;
    }

    public IncidentBuilder Closed(string summary = "Mirror installed; drivers briefed on the crossing.")
    {
        _steps.Add(i => i.Close(summary, People.Supervisor, TestClock.Now));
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
