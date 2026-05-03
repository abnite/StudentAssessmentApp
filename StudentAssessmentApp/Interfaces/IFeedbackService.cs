using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface IFeedbackService
{
    // ── Final Review (Step 3) ─────────────────────────────────────────────────

    /// <summary>
    /// Saves or updates the FINAL advisor feedback and scores (Stage = Final).
    /// Moves the assessment status to FinalInProgress if not already there.
    /// </summary>
    Task SaveFeedbackAsync(
        string studentAssessmentId,
        string advisorId,
        string? overallComments,
        IDictionary<string, string>? perSkillNotes,
        IDictionary<string, int>? advisorScores = null);

    /// <summary>
    /// Step 4 – Advisor marks the final review complete.
    /// Sets status to Completed and stamps ReviewedAtUtc.
    /// </summary>
    Task CompleteReviewAsync(string studentAssessmentId, string advisorId);

    /// <summary>
    /// Explicitly publishes/releases final results to the student.
    /// Sets FinalSentAtUtc. Mirrors SendInterimToStudentAsync for the final stage.
    /// </summary>
    Task SendFinalToStudentAsync(string studentAssessmentId, string advisorId);

    // ── Interim Review (Steps 2.1 – 2.2) ─────────────────────────────────────

    /// <summary>
    /// Step 2.1 – Advisor saves interim scores and comments (Stage = Interim).
    /// Creates or updates the interim AdvisorFeedback record.
    /// Persists InterimAdvisorScore on each StudentRating.
    /// Moves assessment status to InterimInProgress → InterimCompleted.
    /// </summary>
    Task SaveInterimFeedbackAsync(
        string studentAssessmentId,
        string advisorId,
        string? overallComments,
        IDictionary<string, string>? perSkillNotes,
        IDictionary<string, int>? interimScores);

    /// <summary>
    /// Step 2.2 – Marks interim review as sent to the student.
    /// Sets InterimSentAtUtc and moves status to InterimSentToStudent.
    /// </summary>
    Task SendInterimToStudentAsync(string studentAssessmentId, string advisorId);
}
