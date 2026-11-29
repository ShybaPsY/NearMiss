using NearMiss.Domain;

namespace NearMiss.Testing;

public static class People
{
    public static readonly Actor Reporter = new("user-reporter", "Rita Reporter");
    public static readonly Actor Supervisor = new("user-supervisor", "Sam Supervisor");
    public static readonly Actor OtherSupervisor = new("user-supervisor-2", "Sofia Supervisor");
    public static readonly Actor Worker = new("user-worker", "Walter Worker");
    public static readonly Actor Admin = new("user-admin", "Ada Admin");
}
