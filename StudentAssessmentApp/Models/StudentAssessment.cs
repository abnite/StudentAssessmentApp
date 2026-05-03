using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;
using StudentAssessmentApp.Data;

namespace StudentAssessmentApp.Models;

public class StudentAssessment : EntityHelper
{
    [Required]
    public string StudentId { get; set; } = default!;
    public ApplicationUser Student { get; set; } = default!;

    [Required]
    public string AssessmentGroupId { get; set; } = default!;
    public AssessmentGroup AssessmentGroup { get; set; } = default!;

    public AssessmentStatus Status { get; set; } = AssessmentStatus.Draft;

    /// <summary>
    /// Timestamp for the student's INITIAL self-assessment submission.
    /// The initial self-assessment captures the starting score, target score, and optional notes.
    /// </summary>
    public DateTime? SubmittedAtUtc { get; set; }

    /// <summary>
    /// Timestamp for the student's FINAL self-assessment submission at the end of the assessment period.
    /// Final advisor review cannot begin until this is set.
    /// </summary>
    public DateTime? FinalSelfSubmittedAtUtc { get; set; }

    public DateTime? ProposedMeetingUtc { get; set; }

    // ── Interim tracking (Steps 2.1 – 2.3) ───────────────────────────────────
    /// <summary>Set when the advisor saves/completes an interim review (Step 2.1).</summary>
    public DateTime? InterimReviewedAtUtc { get; set; }

    /// <summary>Set when the advisor explicitly sends interim results to the student (Step 2.2).</summary>
    public DateTime? InterimSentAtUtc { get; set; }

    // ── Final tracking (Steps 3 – 5) ─────────────────────────────────────────
    /// <summary>Set when the advisor presses Complete (Step 4). Internal milestone — not visible to student yet.</summary>
    public DateTime? ReviewedAtUtc { get; set; }

    /// <summary>
    /// Set when the advisor explicitly releases final results to the student (Step 5).
    /// Student can only see final scores/feedback AFTER this is set.
    /// </summary>
    public DateTime? FinalSentAtUtc { get; set; }

    // ── Navigation properties ─────────────────────────────────────────────────
    public ICollection<StudentRating> Ratings { get; set; } = new List<StudentRating>();
    public ICollection<StudentProgressNote> ProgressNotes { get; set; } = new List<StudentProgressNote>();

    /// <summary>
    /// All advisor feedback records for this assessment (Interim + Final).
    /// Always filter by Stage when reading: .FirstOrDefault(f => f.Stage == FeedbackStage.Final)
    /// </summary>
    public ICollection<AdvisorFeedback> Feedbacks { get; set; } = new List<AdvisorFeedback>();
}

public enum AssessmentStatus
{
    // ── Initial ───────────────────────────────────────────────────────────────
    Draft                = 0,  // Student filling assessment (Step 1)
    Submitted            = 1,  // Student submitted INITIAL self-assessment — assessment period now in progress

    // ── Interim (optional) ────────────────────────────────────────────────────
    InterimInProgress    = 2,  // Advisor started saving interim scores (Step 2.1 started)
    InterimCompleted     = 3,  // Advisor finished interim review (Step 2.1 done)
    InterimSentToStudent = 4,  // Advisor sent interim results to student (Step 2.2)

    // ── Final self-assessment + advisor final review ────────────────────────
    FinalInProgress            = 5,  // Advisor saving final scores (Step 3)
    Completed                  = 6,  // Advisor pressed Complete — internal milestone (Step 4)
    FinalSentToStudent         = 7,  // Advisor released final results to student (Step 5)
    FinalSelfAssessmentSubmitted = 8,  // Student submitted end-of-term final self-assessment; advisor final review may begin

    // ── Legacy alias ──────────────────────────────────────────────────────────
    UnderReview          = FinalInProgress   // same int value — backwards compat
}
