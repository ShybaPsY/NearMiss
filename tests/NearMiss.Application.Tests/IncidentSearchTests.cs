using NearMiss.Application.Incidents;

namespace NearMiss.Application.Tests;

public class IncidentSearchTests
{
    [Fact]
    public void Sensible_values_are_kept()
    {
        var search = new IncidentSearch
        {
            Text = "forklift",
            From = new DateOnly(2026, 1, 1),
            To = new DateOnly(2026, 1, 31),
            Page = 3,
            PageSize = 50,
        };

        Assert.Equal(search, search.Normalize());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(7, 7)]
    public void The_page_starts_at_one(int page, int expected)
    {
        Assert.Equal(expected, new IncidentSearch { Page = page }.Normalize().Page);
    }

    [Theory]
    [InlineData(0, IncidentSearch.DefaultPageSize)]
    [InlineData(-1, IncidentSearch.DefaultPageSize)]
    [InlineData(1, 1)]
    [InlineData(500, IncidentSearch.MaxPageSize)]
    public void The_page_size_stays_within_limits(int pageSize, int expected)
    {
        Assert.Equal(expected, new IncidentSearch { PageSize = pageSize }.Normalize().PageSize);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  pallet ", "pallet")]
    public void The_text_is_trimmed_and_blank_means_no_filter(string? text, string? expected)
    {
        Assert.Equal(expected, new IncidentSearch { Text = text }.Normalize().Text);
    }

    [Fact]
    public void Very_long_text_is_cut()
    {
        var text = new string('a', IncidentSearch.MaxTextLength + 20);

        Assert.Equal(IncidentSearch.MaxTextLength, new IncidentSearch { Text = text }.Normalize().Text!.Length);
    }

    [Fact]
    public void Dates_typed_in_reverse_are_swapped()
    {
        var search = new IncidentSearch { From = new DateOnly(2026, 2, 1), To = new DateOnly(2026, 1, 1) }.Normalize();

        Assert.Equal(new DateOnly(2026, 1, 1), search.From);
        Assert.Equal(new DateOnly(2026, 2, 1), search.To);
    }
}
