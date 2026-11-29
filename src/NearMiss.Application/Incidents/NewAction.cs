namespace NearMiss.Application.Incidents;

public sealed record NewAction(string Description, string AssigneeId, DateOnly DueDate);
