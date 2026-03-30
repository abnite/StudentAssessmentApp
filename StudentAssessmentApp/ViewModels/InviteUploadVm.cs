using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class InviteUploadVm
{
    [Required] public string GroupId { get; set; } = default!;
    public IFormFile? Csv { get; set; }
    public string? DefaultMessage { get; set; } 
}