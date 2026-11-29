using NearMiss.Application.Incidents;
using NearMiss.Domain;

namespace NearMiss.Application.Tests;

public class IncidentCsvTests
{
    [Fact]
    public void The_export_has_a_header_and_one_line_per_incident()
    {
        var item = new IncidentListItem(
            7,
            "Forklift nearly hit a pedestrian",
            IncidentType.NearMiss,
            Severity.High,
            IncidentStatus.UnderInvestigation,
            "Warehouse B",
            new DateTimeOffset(2026, 3, 9, 14, 30, 0, TimeSpan.FromHours(-3)),
            new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero),
            "Rita Reporter",
            null,
            true,
            2);
        using var writer = new StringWriter();

        IncidentCsv.Write([item], writer);

        Assert.Equal(
            IncidentCsv.Header + "\r\n" +
            "7,Forklift nearly hit a pedestrian,NearMiss,High,UnderInvestigation,Warehouse B," +
            "2026-03-09T17:30:00Z,2026-03-10T09:00:00Z,Rita Reporter,,true,2\r\n",
            writer.ToString());
    }

    [Fact]
    public void An_empty_list_still_has_the_header()
    {
        using var writer = new StringWriter();

        IncidentCsv.Write([], writer);

        Assert.Equal(IncidentCsv.Header + "\r\n", writer.ToString());
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("plain", "plain")]
    [InlineData("a, b", "\"a, b\"")]
    [InlineData("say \"stop\"", "\"say \"\"stop\"\"\"")]
    [InlineData("line 1\nline 2", "\"line 1\nline 2\"")]
    [InlineData("line 1\r\nline 2", "\"line 1\r\nline 2\"")]
    public void Values_are_quoted_when_needed(string? value, string expected)
    {
        Assert.Equal(expected, IncidentCsv.Field(value));
    }

    [Theory]
    [InlineData("=HYPERLINK(\"http://evil\")", "\"'=HYPERLINK(\"\"http://evil\"\")\"")]
    [InlineData("+1+1", "'+1+1")]
    [InlineData("-2", "'-2")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("\tTabbed", "'\tTabbed")]
    public void Text_that_a_spreadsheet_would_run_as_a_formula_is_defused(string value, string expected)
    {
        Assert.Equal(expected, IncidentCsv.Field(value));
    }
}
