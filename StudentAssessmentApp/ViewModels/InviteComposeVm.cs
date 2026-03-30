using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class InviteComposeVm
{
    [Required] public string GroupId { get; set; } = default!;
    public string? Message { get; set; }
    public List<string> Recipients { get; set; } = new();
    [EmailAddress] public string? NewEmail { get; set; }
}