namespace NearMiss.Testing;

public static class TestClock
{
    /// <summary>The "current time" used throughout the tests.</summary>
    public static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

    public static DateOnly Today => DateOnly.FromDateTime(Now.UtcDateTime);
}
