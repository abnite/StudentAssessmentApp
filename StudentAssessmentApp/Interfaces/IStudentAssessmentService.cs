using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface IStudentAssessmentService
{
    Task<string> EnsureStudentAssessmentAsync(string studentId, string groupId);
    Task<StudentAssessment?> GetAsync(string studentAssessmentId);
    Task UpsertRatingAsync(string studentAssessmentId, string studentId, string skillId, int current, int target, string? note);
    Task SubmitAsync(string studentAssessmentId, string studentId);
    Task UpsertFinalSelfRatingAsync(string studentAssessmentId, string studentId, string skillId, int finalScore, string? reflectionNote);
    Task SubmitFinalSelfAssessmentAsync(string studentAssessmentId, string studentId);
    Task<IReadOnlyList<StudentAssessment>> ListPendingForAdvisorAsync(string advisorId);

    /// <summary>
    /// Full list — used by the existing GetAsync pipeline and internal services.
    /// NOT used for the dashboard (too expensive at scale).
    /// </summary>
    Task<IReadOnlyList<StudentAssessment>> ListForStudentAsync(string studentId);

    /// <summary>
    /// Dashboard summary — returns counts per status group plus the
    /// <paramref name="previewCount"/> most recent items per group.
    /// Avoids loading all records for the summary page.
    /// </summary>
    Task<StudentDashboardData> GetDashboardDataAsync(string studentId, int previewCount = 3);

    /// <summary>
    /// Full paginated list for the My Assessments page, optionally filtered by status group.
    /// statusGroup: "draft" | "underreview" | "completed" | null (all)
    /// </summary>
    Task<(IReadOnlyList<StudentAssessment> Items, int TotalCount)> ListPagedForStudentAsync(
        string studentId, string? statusGroup, int page, int pageSize = 10);
}

/// <summary>
/// Lightweight result for the dashboard — counts + previews only.
/// </summary>
public class StudentDashboardData
{
    public int DraftCount { get; set; }
    public int UnderReviewCount { get; set; }
    public int CompletedCount { get; set; }

    public List<StudentAssessment> DraftPreview { get; set; } = new();
    public List<StudentAssessment> UnderReviewPreview { get; set; } = new();
    public List<StudentAssessment> CompletedPreview { get; set; } = new();
    public List<StudentAssessment> UpcomingMeetings { get; set; } = new();
}
