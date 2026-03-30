using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;
using StudentAssessmentApp.Data;

namespace StudentAssessmentApp.Models;

/// <summary>
/// Step 2.X – A note the student can add at any time after submitting the initial assessment.
/// Notes are per-skill (optional) or general, and are visible to the Advisor during
/// interim and final reviews.
/// </summary>
public class StudentProgressNote : EntityHelper
{
    [Required]
    public string StudentAssessmentId { get; set; } = default!;
    public StudentAssessment StudentAssessment { get; set; } = default!;

    /// <summary>
    /// Optional – if null the note is a general progress note, not skill-specific.
    /// </summary>
    public string? SkillId { get; set; }
    public Skill? Skill { get; set; }

    [Required, MaxLength(1000)]
    public string Note { get; set; } = default!;
}
