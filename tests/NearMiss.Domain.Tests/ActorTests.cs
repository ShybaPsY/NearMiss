using NearMiss.Domain;

namespace NearMiss.Domain.Tests;

public class ActorTests
{
    [Fact]
    public void An_actor_keeps_its_id_and_trimmed_name()
    {
        var actor = new Actor("user-1", "  Rita Reporter ");

        Assert.Equal("user-1", actor.Id);
        Assert.Equal("Rita Reporter", actor.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_actor_needs_an_id(string id)
    {
        var error = Assert.Throws<DomainException>(() => new Actor(id, "Rita Reporter"));

        Assert.Equal("A user id is required.", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_actor_needs_a_name(string name)
    {
        var error = Assert.Throws<DomainException>(() => new Actor("user-1", name));

        Assert.Equal("Name is required.", error.Message);
    }

    [Fact]
    public void A_missing_name_is_reported_like_an_empty_one()
    {
        var error = Assert.Throws<DomainException>(() => new Actor("user-1", null!));

        Assert.Equal("Name is required.", error.Message);
    }
}
