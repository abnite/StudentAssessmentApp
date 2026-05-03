using StudentAssessmentApp.Helpers;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class AssessmentComparisonVm
{
    public string StudentAssessmentId { get; set; } = default!;
    public string GroupId { get; set; } = default!;
    public string GroupName { get; set; } = default!;
    public string StudentName { get; set; } = default!;
    public DateTime? InitialSubmittedAtUtc { get; set; }
    public DateTime? FinalAssessmentAvailableAtUtc { get; set; }
    public DateTime? FinalSelfSubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? FinalSentAtUtc { get; set; }
    public bool IsLocked { get; set; }
    public bool FinalSelfAssessmentSubmitted => FinalSelfSubmittedAtUtc.HasValue;
    public bool FinalResultsReleased => FinalSentAtUtc.HasValue;
    public bool FinalSelfAssessmentOpenNow => InitialSubmittedAtUtc.HasValue
                                              && FinalAssessmentAvailableAtUtc.HasValue
                                              && DateTime.UtcNow >= FinalAssessmentAvailableAtUtc.Value
                                              && !FinalSelfAssessmentSubmitted
                                              && !IsLocked;

    public List<Row> Ratings { get; set; } = new();

    public int TargetAchievedCount => Ratings.Count(r => r.TargetAchieved == true);
    public int FinalScoreCount => Ratings.Count(r => r.FinalScore.HasValue);
    public double? AverageProgress => Ratings.Any(r => r.ProgressMade.HasValue)
        ? Math.Round(Ratings.Where(r => r.ProgressMade.HasValue).Average(r => r.ProgressMade!.Value), 1)
        : null;
    public double? AverageGapToTarget => Ratings.Any(r => r.GapToTarget.HasValue)
        ? Math.Round(Ratings.Where(r => r.GapToTarget.HasValue).Average(r => r.GapToTarget!.Value), 1)
        : null;

    public record Row(
        string SkillId,
        string SkillName,
        ImportanceLevel Importance,
        int InitialScore,
        int TargetScore,
        int? FinalScore,
        string? InitialNote,
        string? FinalReflectionNote,
        int? AdvisorScore,
        string? AdvisorNote)
    {
        public int? ProgressMade => FinalScore.HasValue ? FinalScore.Value - InitialScore : null;
        public int? GapToTarget => FinalScore.HasValue
            ? AssessmentWorkflowHelper.GetRemainingGapToTarget(TargetScore, FinalScore.Value)
            : null;
        public bool? TargetAchieved => FinalScore.HasValue ? FinalScore.Value >= TargetScore : null;
        public bool? AdvisorTargetAchieved => AdvisorScore.HasValue ? AdvisorScore.Value >= TargetScore : null;
    }

    public static AssessmentComparisonVm From(StudentAssessment sa)
    {
        var finalFeedback = sa.Feedbacks.FirstOrDefault(f => f.Stage == FeedbackStage.Final && f.IsDeleted != true);
        var finalNotes = finalFeedback?.PerSkillNotes ?? new Dictionary<string, string>();

        return new AssessmentComparisonVm
        {
            StudentAssessmentId = sa.Id,
            GroupId = sa.AssessmentGroupId,
            GroupName = sa.AssessmentGroup.Name,
            StudentName = $"{sa.Student?.FirstName} {sa.Student?.LastName}".Trim(),
            InitialSubmittedAtUtc = sa.SubmittedAtUtc,
            FinalAssessmentAvailableAtUtc = AssessmentWorkflowHelper.GetFinalSelfAssessmentAvailableAtUtc(sa),
            FinalSelfSubmittedAtUtc = sa.FinalSelfSubmittedAtUtc,
            ReviewedAtUtc = sa.ReviewedAtUtc,
            FinalSentAtUtc = sa.FinalSentAtUtc,
            IsLocked = sa.Status == AssessmentStatus.Completed
                       || sa.Status == AssessmentStatus.FinalSentToStudent
                       || sa.ReviewedAtUtc.HasValue,
            Ratings = sa.AssessmentGroup.Skills
                .OrderBy(s => s.DisplayOrder)
                .Select(s =>
                {
                    var rating = sa.Ratings.FirstOrDefault(r => r.SkillId == s.Id);
                    finalNotes.TryGetValue(s.Id, out var advisorNote);
                    return new Row(
                        s.Id,
                        s.Name,
                        s.Importance,
                        rating?.Current ?? 1,
                        rating?.Target ?? 3,
                        rating?.FinalSelfScore,
                        rating?.StudentNote,
                        rating?.FinalReflectionNote,
                        rating?.AdvisorScore,
                        advisorNote);
                })
                .ToList()
        };
    }
}
