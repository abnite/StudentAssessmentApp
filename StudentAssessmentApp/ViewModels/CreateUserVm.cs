using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class CreateUserVm
{
    [Required, EmailAddress, Display(Name="Email (username)")]
    public string Email { get; set; } = default!;

    [Required, StringLength(64)]
    public string FirstName { get; set; } = default!;

    [Required, StringLength(64)]
    public string LastName { get; set; } = default!;

    [Phone, Display(Name="Phone (optional)")]
    public string? PhoneNumber { get; set; }

    [Required, Display(Name="Role")]
    public string Role { get; set; } = "Student"; // "Student", "Advisor", or "Admin"

    [Display(Name="Set a temporary password now")]
    public bool UseTemporaryPassword { get; set; } = false;

    [Display(Name="Temporary password (optional)")]
    [StringLength(100, MinimumLength = 6)]
    public string? TemporaryPassword { get; set; }

    [Display(Name="Send welcome email")]
    public bool SendWelcomeEmail { get; set; } = true;
}