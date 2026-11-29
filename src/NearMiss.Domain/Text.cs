namespace NearMiss.Domain;

/// <summary>Checks and cleans the free-text fields people type in.</summary>
internal static class Text
{
    public static string Required(string? value, string field, int maxLength, string? missingMessage = null)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new DomainException(missingMessage ?? $"{field} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{field} must be at most {maxLength} characters.");
        }

        return trimmed;
    }
}
