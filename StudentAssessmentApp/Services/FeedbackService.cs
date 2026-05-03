using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class FeedbackService : IFeedbackService
{
    private readonly StudentAssesmentDbContext _db;
    public FeedbackService(StudentAssesmentDbContext db) => _db = db;

    // ── Shared helpers ────────────────────────────────────────────────────────

    private async Task<StudentAssessment> LoadAssessmentForAdvisorAsync(
        string studentAssessmentId, string advisorId)
    {
        var sa = await _db.StudentAssessments
                          .Include(x => x.AssessmentGroup)
                          .Include(x => x.Ratings)
                          .FirstOrDefaultAsync(x => x.Id == studentAssessmentId && (x.IsDeleted != true))
                 ?? throw new KeyNotFoundException("Student assessment not found.");

        if (sa.AssessmentGroup.AdvisorId != advisorId)
            throw new UnauthorizedAccessException("You do not own this assessment group.");

        return sa;
    }

    private static string? SerializePerSkillNotes(IDictionary<string, string>? notes)
        => notes == null ? null : JsonConvert.SerializeObject(notes);

    private static bool IsLocked(StudentAssessment sa)
        => sa.Status == AssessmentStatus.Completed
        || sa.Status == AssessmentStatus.FinalSentToStudent
        || sa.ReviewedAtUtc.HasValue;

    // ── Final Review (Steps 3 – 5) ────────────────────────────────────────────

    public async Task SaveFeedbackAsync(
        string studentAssessmentId,
        string advisorId,
        string? overallComments,
        IDictionary<string, string>? perSkillNotes,
        IDictionary<string, int>? advisorScores = null)
    {
        var sa = await LoadAssessmentForAdvisorAsync(studentAssessmentId, advisorId);

        if (sa.FinalSelfSubmittedAtUtc == null)
            throw new InvalidOperationException("The student must submit the final self-assessment before the advisor can begin the final review.");

        if (IsLocked(sa))
            throw new InvalidOperationException("This assessment is locked because the final review has already been completed.");

        // Persist final advisor scores
        if (advisorScores != null && advisorScores.Any())
            foreach (var rating in sa.Ratings)
                if (advisorScores.TryGetValue(rating.SkillId, out var score) && score is >= 1 and <= 5)
                    rating.AdvisorScore = score;

        // Upsert FINAL feedback — explicit Stage filter prevents touching Interim record (#2 fix)
        var fb = await _db.AdvisorFeedbacks
                          .FirstOrDefaultAsync(f => f.StudentAssessmentId == studentAssessmentId
                                                 && f.Stage == FeedbackStage.Final
                                                 && (f.IsDeleted != true));

        if (fb == null)
        {
            _db.AdvisorFeedbacks.Add(new AdvisorFeedback
            {
                StudentAssessmentId = studentAssessmentId,
                AdvisorId           = advisorId,
                Stage               = FeedbackStage.Final,
                OverallComments     = overallComments?.Trim(),
                PerSkillNotesJson   = SerializePerSkillNotes(perSkillNotes)
            });
        }
        else
        {
            fb.AdvisorId         = advisorId;
            fb.OverallComments   = overallComments?.Trim();
            fb.PerSkillNotesJson = SerializePerSkillNotes(perSkillNotes);
        }

        // Advance to FinalInProgress only — do NOT set Completed here
        if (sa.Status != AssessmentStatus.FinalInProgress)
            sa.Status = AssessmentStatus.FinalInProgress;

        await _db.SaveChangesAsync();
    }

    public async Task CompleteReviewAsync(string studentAssessmentId, string advisorId)
    {
        // Must have a saved FINAL feedback record first
        var fb = await _db.AdvisorFeedbacks
            .FirstOrDefaultAsync(f => f.StudentAssessmentId == studentAssessmentId
                                   && f.Stage == FeedbackStage.Final
                                   && (f.IsDeleted != true))
            ?? throw new KeyNotFoundException("Save the final review before completing.");

        var sa = await LoadAssessmentForAdvisorAsync(studentAssessmentId, advisorId);

        if (sa.FinalSelfSubmittedAtUtc == null)
            throw new InvalidOperationException("The student must submit the final self-assessment before the final review can be completed.");

        if (IsLocked(sa))
            throw new InvalidOperationException("This assessment is already locked.");

        if (sa.Ratings.Any(r => !r.AdvisorScore.HasValue))
            throw new InvalidOperationException("Set advisor scores for every skill before completing the review.");

        // Completed = advisor done internally. Student cannot see results until SendFinalToStudentAsync.
        sa.Status        = AssessmentStatus.Completed;
        sa.ReviewedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SendFinalToStudentAsync(string studentAssessmentId, string advisorId)
    {
        var sa = await LoadAssessmentForAdvisorAsync(studentAssessmentId, advisorId);

        // #2 fix: only allow release AFTER advisor has marked complete
        if (sa.Status != AssessmentStatus.Completed && sa.Status != AssessmentStatus.FinalSentToStudent)
            throw new InvalidOperationException("Complete the final review before releasing results to the student.");

        sa.FinalSentAtUtc = DateTime.UtcNow;
        sa.Status         = AssessmentStatus.FinalSentToStudent;  // #2 fix: distinct release status
        await _db.SaveChangesAsync();
    }

    // ── Interim Review (Steps 2.1 – 2.2) ─────────────────────────────────────

    public async Task SaveInterimFeedbackAsync(
        string studentAssessmentId,
        string advisorId,
        string? overallComments,
        IDictionary<string, string>? perSkillNotes,
        IDictionary<string, int>? interimScores)
    {
        var sa = await LoadAssessmentForAdvisorAsync(studentAssessmentId, advisorId);

        if (sa.Status == AssessmentStatus.Draft)
            throw new InvalidOperationException("Cannot review an assessment that has not been submitted.");

        // #4 fix: prevent editing interim after final review has started
        if (sa.Status >= AssessmentStatus.FinalInProgress)
            throw new InvalidOperationException("Cannot modify the interim review after the final self-assessment has been submitted or the final review has started.");

        // Persist interim scores
        if (interimScores != null && interimScores.Any())
            foreach (var rating in sa.Ratings)
                if (interimScores.TryGetValue(rating.SkillId, out var score) && score is >= 1 and <= 5)
                    rating.InterimAdvisorScore = score;

        // Upsert INTERIM feedback — explicit Stage filter
        var fb = await _db.AdvisorFeedbacks
                          .FirstOrDefaultAsync(f => f.StudentAssessmentId == studentAssessmentId
                                                 && f.Stage == FeedbackStage.Interim
                                                 && (f.IsDeleted != true));

        if (fb == null)
        {
            _db.AdvisorFeedbacks.Add(new AdvisorFeedback
            {
                StudentAssessmentId = studentAssessmentId,
                AdvisorId           = advisorId,
                Stage               = FeedbackStage.Interim,
                OverallComments     = overallComments?.Trim(),
                PerSkillNotesJson   = SerializePerSkillNotes(perSkillNotes)
            });
        }
        else
        {
            fb.AdvisorId         = advisorId;
            fb.OverallComments   = overallComments?.Trim();
            fb.PerSkillNotesJson = SerializePerSkillNotes(perSkillNotes);
        }

        sa.InterimReviewedAtUtc = DateTime.UtcNow;

        // #1 fix: always advance to InterimCompleted when advisor saves interim
        // (InterimInProgress was "started", InterimCompleted means "saved at least once")
        if (sa.Status == AssessmentStatus.Submitted || sa.Status == AssessmentStatus.InterimInProgress)
            sa.Status = AssessmentStatus.InterimCompleted;

        await _db.SaveChangesAsync();
    }

    public async Task SendInterimToStudentAsync(string studentAssessmentId, string advisorId)
    {
        var sa = await LoadAssessmentForAdvisorAsync(studentAssessmentId, advisorId);

        if (sa.InterimReviewedAtUtc == null)
            throw new InvalidOperationException("Save an interim review before sending it to the student.");

        sa.InterimSentAtUtc = DateTime.UtcNow;
        sa.Status           = AssessmentStatus.InterimSentToStudent;
        await _db.SaveChangesAsync();
    }
}
