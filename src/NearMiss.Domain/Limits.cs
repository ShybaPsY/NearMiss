namespace NearMiss.Domain;

/// <summary>Maximum text lengths, shared by the rules, the database schema and the forms.</summary>
public static class Limits
{
    public const int Title = 120;
    public const int Description = 4000;
    public const int Location = 120;
    public const int RootCause = 2000;
    public const int ActionDescription = 500;
    public const int Notes = 1000;
    public const int Summary = 2000;
    public const int PersonName = 100;
}
