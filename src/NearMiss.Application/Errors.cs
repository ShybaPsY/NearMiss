namespace NearMiss.Application;

/// <summary>The thing asked for does not exist, or the user is not allowed to know it exists.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The user is signed in but their role does not allow this.</summary>
public sealed class ForbiddenException(string message = "You are not allowed to do that.") : Exception(message);

/// <summary>Someone else saved the same incident first; the change was not applied.</summary>
public sealed class ConcurrencyConflictException(Exception? inner = null) : Exception(
    "Someone else changed this incident while you were working on it. Reload the page and try again.", inner);
