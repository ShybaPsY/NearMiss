namespace NearMiss.Application.Incidents;

/// <summary>Writes the incident list as CSV (RFC 4180) that is safe to open in a spreadsheet.</summary>
public static class IncidentCsv
{
    public const string Header =
        "Id,Title,Type,Severity,Status,Location,OccurredAt,ReportedAt,ReportedBy,Investigator,InvestigationOverdue,OpenActions";

    public static void Write(IEnumerable<IncidentListItem> items, TextWriter writer) =>
        throw new NotImplementedException();

    /// <summary>
    /// Quotes a value when needed, and defuses text a spreadsheet would run as a formula
    /// (CSV injection), since titles and locations are typed in by users.
    /// </summary>
    public static string Field(string? value) => throw new NotImplementedException();
}
