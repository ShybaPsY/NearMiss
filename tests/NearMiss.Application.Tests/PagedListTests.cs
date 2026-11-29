using NearMiss.Application.Incidents;

namespace NearMiss.Application.Tests;

public class PagedListTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(20, 1)]
    [InlineData(21, 2)]
    [InlineData(40, 2)]
    [InlineData(41, 3)]
    public void Pages_are_counted_from_the_total(int total, int pages)
    {
        Assert.Equal(pages, new PagedList<int>([], 1, 20, total).TotalPages);
    }

    [Fact]
    public void The_first_page_has_only_a_next_page()
    {
        var page = new PagedList<int>([], 1, 20, 45);

        Assert.False(page.HasPrevious);
        Assert.True(page.HasNext);
    }

    [Fact]
    public void The_last_page_has_only_a_previous_page()
    {
        var page = new PagedList<int>([], 3, 20, 45);

        Assert.True(page.HasPrevious);
        Assert.False(page.HasNext);
    }
}
