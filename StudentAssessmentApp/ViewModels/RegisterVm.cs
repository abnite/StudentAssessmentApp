using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class RegisterVm
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
    [Required, StringLength(64)]
    public string FirstName { get; set; } = "";
    [Required, StringLength(64)]
    public string LastName { get; set; } = "";
    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
    [DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = "";
    public string? ReturnUrl { get; set; }
}