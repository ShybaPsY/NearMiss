using System.Globalization;
using NearMiss.Application.Incidents;

namespace NearMiss.Web.Models;

/// <summary>Turns a search back into query-string values, for paging and export links.</summary>
public static class SearchQuery
{
    public static Dictionary<string, string> Of(IncidentSearch search, int? page = null)
    {
        var values = new Dictionary<string, string>();
        if (search.Status is { } status)
        {
            values["Status"] = status.ToString();
        }

        if (search.Severity is { } severity)
        {
            values["Severity"] = severity.ToString();
        }

        if (search.Type is { } type)
        {
            values["Type"] = type.ToString();
        }

        if (search.Text is { } text)
        {
            values["Text"] = text;
        }

        if (search.From is { } from)
        {
            values["From"] = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (search.To is { } to)
        {
            values["To"] = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (search.OverdueOnly)
        {
            values["OverdueOnly"] = "true";
        }

        if (search.Sort != IncidentSort.Newest)
        {
            values["Sort"] = search.Sort.ToString();
        }

        if ((page ?? search.Page) is > 1 and var p)
        {
            values["Page"] = p.ToString(CultureInfo.InvariantCulture);
        }

        if (search.PageSize != IncidentSearch.DefaultPageSize)
        {
            values["PageSize"] = search.PageSize.ToString(CultureInfo.InvariantCulture);
        }

        return values;
    }
}
