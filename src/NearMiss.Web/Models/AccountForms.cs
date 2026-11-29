using System.ComponentModel.DataAnnotations;
using NearMiss.Application.Users;

namespace NearMiss.Web.Models;

public sealed class LoginForm
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public string? ReturnUrl { get; set; }
}

/// <param name="NeedsDemoTerms">This browser has not accepted the demo terms yet.</param>
public sealed record LoginPage(
    LoginForm Form, IReadOnlyList<(string Email, string Name, Role Role)> DemoPeople, bool NeedsDemoTerms);

public sealed class RegisterForm
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(Domain.Limits.PersonName, ErrorMessage = "Name must be at most {1} characters.")]
    [Display(Name = "Your name")]
    public string? DisplayName { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Give your test space a name.")]
    [StringLength(100, ErrorMessage = "The name must be at most {1} characters.")]
    [Display(Name = "Name of your test space")]
    public string? SpaceName { get; set; } = "My test space";

    [Display(Name = "Start with a copy of the sample incidents and four fake colleagues")]
    public bool StartWithSamples { get; set; } = true;

    [MustBeTicked(ErrorMessage = "Read the terms above and tick the box to continue.")]
    [Display(Name = "I have read this and I agree.")]
    public bool AcceptTerms { get; set; }
}

public sealed class CreateUserForm
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(Domain.Limits.PersonName, ErrorMessage = "Name must be at most {1} characters.")]
    [Display(Name = "Name")]
    public string? DisplayName { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Choose a role.")]
    public Role? Role { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "First password")]
    public string? Password { get; set; }
}

/// <param name="Locked">A shared sample account of the demo, which nobody may change.</param>
public sealed record UserRow(string Id, string Name, string Email, Role Role, bool IsActive, bool IsMe, bool Locked);

/// <summary>
/// A checkbox that must be ticked. Checked on the server only: [Range] on a bool would make the
/// client-side validator compare "true" as a number and refuse even a ticked box.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class MustBeTickedAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is true;
}
