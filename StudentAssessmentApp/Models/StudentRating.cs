using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;

namespace StudentAssessmentApp.Models;

public class StudentRating : EntityHelper
{
    [Required]
    public string StudentAssessmentId { get; set; } = default!;
    public StudentAssessment StudentAssessment { get; set; } = default!;

    [Required]
    public string SkillId { get; set; } = default!;
    public Skill Skill { get; set; } = default!;

    [Range(1,5)]
    public int Current { get; set; }

    [Range(1,5)]
    public int Target { get; set; }

    [MaxLength(400)]
    public string? StudentNote { get; set; }

    /// <summary>
    /// Student's final self-assessment score submitted at the end of the assessment period.
    /// Used to compare against the initial score and the original target before advisor review.
    /// </summary>
    [Range(1, 5)]
    public int? FinalSelfScore { get; set; }

    /// <summary>
    /// Student reflection/progress note captured with the final self-assessment.
    /// </summary>
    [MaxLength(1000)]
    public string? FinalReflectionNote { get; set; }

    /// <summary>
    /// Score set by the advisor during review (1–5). Null until the advisor saves their assessment.
    /// Compare against <see cref="Target"/> to determine if the student met their goal.
    /// </summary>
    [Range(1, 5)]
    public int? AdvisorScore { get; set; }

    /// <summary>
    /// Score set by the advisor during the optional INTERIM review (Step 2.1).
    /// Null until an interim review is saved.
    /// </summary>
    [Range(1, 5)]
    public int? InterimAdvisorScore { get; set; }
}
