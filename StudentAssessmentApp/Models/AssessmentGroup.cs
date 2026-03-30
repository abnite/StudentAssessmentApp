using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;
using StudentAssessmentApp.Data;

namespace StudentAssessmentApp.Models;

public class AssessmentGroup : EntityHelper
{
    [Required, MaxLength(160)]
    public string Name { get; set; } = default!;

    [MaxLength(400)]
    public string? Description { get; set; }

    // Owner (Advisor)
    [Required]
    public string AdvisorId { get; set; } = default!;
    public ApplicationUser Advisor { get; set; } = default!;

    public bool IsArchived { get; set; } = false;
    
    // Number of months for target assessment (default 12)
    public int TargetMonths { get; set; } = 12;
    
    public string? GroupJoinToken { get; set; }
    public bool JoinLinkEnabled { get; set; } = false;
    public DateTime? JoinLinkExpiresAtUtc { get; set; }

    public ICollection<Skill> Skills { get; set; } = new List<Skill>();
    public ICollection<StudentAssessment> StudentAssessments { get; set; } = new List<StudentAssessment>();
}