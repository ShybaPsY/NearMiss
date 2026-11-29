using System.ComponentModel.DataAnnotations;
using NearMiss.Domain;

namespace NearMiss.Web.Models;

public sealed class ReportForm
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(Limits.Title, ErrorMessage = "Title must be at most {1} characters.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(Limits.Description, ErrorMessage = "Description must be at most {1} characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose what kind of incident it was.")]
    public IncidentType? Type { get; set; }

    [Required(ErrorMessage = "Choose how serious it was.")]
    public Severity? Severity { get; set; }

    [Required(ErrorMessage = "Location is required.")]
    [StringLength(Limits.Location, ErrorMessage = "Location must be at most {1} characters.")]
    public string? Location { get; set; }

    [Required(ErrorMessage = "Say when it happened.")]
    [Display(Name = "When")]
    public DateTime? OccurredAt { get; set; }
}

public sealed class StartInvestigationForm
{
    [Required(ErrorMessage = "Choose the investigator.")]
    [Display(Name = "Investigator")]
    public string? InvestigatorId { get; set; }
}

public sealed class RootCauseForm
{
    [Required(ErrorMessage = "Root cause is required.")]
    [StringLength(Limits.RootCause, ErrorMessage = "Root cause must be at most {1} characters.")]
    [Display(Name = "Root cause")]
    public string? Text { get; set; }
}

public sealed class AddActionForm
{
    [Required(ErrorMessage = "Describe the action.")]
    [StringLength(Limits.ActionDescription, ErrorMessage = "Action must be at most {1} characters.")]
    [Display(Name = "Action")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose who will do it.")]
    [Display(Name = "Assigned to")]
    public string? AssigneeId { get; set; }

    [Required(ErrorMessage = "Choose the due date.")]
    [Display(Name = "Due")]
    public DateOnly? DueDate { get; set; }
}

/// <summary>Completing or cancelling one action: the notes or the reason.</summary>
public sealed class ActionNoteForm
{
    [Required(ErrorMessage = "This field is required.")]
    [StringLength(Limits.Notes, ErrorMessage = "Must be at most {1} characters.")]
    public string? Notes { get; set; }

    /// <summary>Where to go back after the step (the "My actions" page), when it is a local address.</summary>
    public string? ReturnUrl { get; set; }
}

public sealed class CloseForm
{
    [Required(ErrorMessage = "Closing summary is required.")]
    [StringLength(Limits.Summary, ErrorMessage = "Closing summary must be at most {1} characters.")]
    [Display(Name = "Closing summary")]
    public string? Summary { get; set; }
}

public sealed class ReopenForm
{
    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(Limits.Notes, ErrorMessage = "Reason must be at most {1} characters.")]
    public string? Reason { get; set; }
}
