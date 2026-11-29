namespace NearMiss.Domain;

/// <summary>
/// A person taking part in an incident. The name is stored as it was at the time,
/// so the history keeps reading correctly if the user is renamed later.
/// </summary>
public sealed record Actor
{
    public Actor(string id, string name)
    {
        throw new NotImplementedException();
    }

    public string Id { get; }

    public string Name { get; }
}
