using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class SetPasswordVm
{
    [Required] public string UserId { get; set; } = default!;
    [Required] public string Token { get; set; } = default!;
    [Required, StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = default!;
    [DataType(DataType.Password), Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = default!;
}