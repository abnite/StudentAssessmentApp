using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using StudentAssesment.CommonEntities;
using StudentAssessmentApp.Data;

namespace StudentAssessmentApp.Models;

/// <summary>
/// Identifies which stage of the assessment workflow a feedback record belongs to.
/// Each StudentAssessment may have at most ONE record per stage (enforced by unique index).
/// </summary>
public enum FeedbackStage
{
    Interim = 0,   // Step 2.1 – mid-semester optional review
    Final   = 1    // Step 3   – end-of-semester review
}

public class AdvisorFeedback : EntityHelper
{
    [Required]
    public string StudentAssessmentId { get; set; } = default!;
    public StudentAssessment StudentAssessment { get; set; } = default!;

    [Required]
    public string AdvisorId { get; set; } = default!;
    public ApplicationUser Advisor { get; set; } = default!;

    /// <summary>
    /// Identifies whether this is an Interim or Final feedback record.
    /// The database enforces at most one active record per (StudentAssessmentId, Stage).
    /// </summary>
    public FeedbackStage Stage { get; set; } = FeedbackStage.Final;

    [MaxLength(2000)]
    public string? OverallComments { get; set; }

    public string? PerSkillNotesJson { get; set; }

    [NotMapped]
    public IDictionary<string, string> PerSkillNotes
        => string.IsNullOrWhiteSpace(PerSkillNotesJson)
            ? new Dictionary<string, string>()
            : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(PerSkillNotesJson)
              ?? new Dictionary<string, string>();
}
