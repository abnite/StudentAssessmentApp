using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;

namespace StudentAssessmentApp.Models;

public class Skill : EntityHelper
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = default!;

    [Required]
    public ImportanceLevel Importance { get; set; }

    // FK
    [Required]
    public string AssessmentGroupId { get; set; } = default!;
    public AssessmentGroup AssessmentGroup { get; set; } = default!;

    public int DisplayOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public enum ImportanceLevel
{
    NotAtAll=0, 
    Low=1, 
    Slightly=2, 
    Neutral=3, 
    Very=4,
    Extremely=5
}
