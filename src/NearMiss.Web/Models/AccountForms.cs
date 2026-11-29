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

public sealed record LoginPage(LoginForm Form, IReadOnlyList<(string Email, string Name, Role Role)> DemoPeople);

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

public sealed record UserRow(string Id, string Name, string Email, Role Role, bool IsActive, bool IsMe);
