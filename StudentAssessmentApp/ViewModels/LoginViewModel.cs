using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class LoginViewModel
{
    public string? ReturnUrl { get; set; }
    [Required]
    [EmailAddress]
    [Display(Name ="User Name")]
    public string? Email { get; set; }

    [Required(ErrorMessage ="Enter Password"),DataType(DataType.Password)]
    public string? Password { get; set; }
    [Display(Name ="Remember me")]
    public bool RememberMe { get; set; }
}