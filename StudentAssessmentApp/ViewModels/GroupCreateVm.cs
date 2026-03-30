using System.ComponentModel.DataAnnotations;

namespace StudentAssessmentApp.ViewModels;

public class GroupCreateVm
{
    [Required, StringLength(160)]
    public string Name { get; set; } = default!;
    
    [StringLength(400)]
    public string? Description { get; set; }
    
    [Range(1, 60, ErrorMessage = "Target months must be between 1 and 60")]
    public int TargetMonths { get; set; } = 12;
}