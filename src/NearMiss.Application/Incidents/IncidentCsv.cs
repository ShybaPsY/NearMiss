using System.Globalization;

namespace NearMiss.Application.Incidents;

/// <summary>Writes the incident list as CSV (RFC 4180) that is safe to open in a spreadsheet.</summary>
public static class IncidentCsv
{
    public const string Header =
        "Id,Title,Type,Severity,Status,Location,OccurredAt,ReportedAt,ReportedBy,Investigator,InvestigationOverdue,OpenActions";

    public static void Write(IEnumerable<IncidentListItem> items, TextWriter writer)
    {
        writer.Write(Header);
        writer.Write("\r\n");
        foreach (var item in items)
        {
            string[] fields =
            [
                item.Id.ToString(CultureInfo.InvariantCulture),
                Field(item.Title),
                item.Type.ToString(),
                item.Severity.ToString(),
                item.Status.ToString(),
                Field(item.Location),
                Timestamp(item.OccurredAt),
                Timestamp(item.ReportedAt),
                Field(item.ReportedByName),
                Field(item.InvestigatorName),
                item.InvestigationOverdue ? "true" : "false",
                item.OpenActions.ToString(CultureInfo.InvariantCulture),
            ];
            writer.Write(string.Join(',', fields));
            writer.Write("\r\n");
        }
    }

    /// <summary>
    /// Quotes a value when needed, and defuses text a spreadsheet would run as a formula
    /// (CSV injection), since titles and locations are typed in by users.
    /// </summary>
    public static string Field(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        return value.AsSpan().IndexOfAny(",\"\r\n") >= 0
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;
    }

    private static string Timestamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
