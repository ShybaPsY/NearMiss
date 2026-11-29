namespace NearMiss.Domain;

/// <summary>
/// A business rule was broken. The message is written for the person using the system,
/// so the user interface can show it as it is.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
