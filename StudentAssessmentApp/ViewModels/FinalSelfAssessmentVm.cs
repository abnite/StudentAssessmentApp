using StudentAssessmentApp.Helpers;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class FinalSelfAssessmentVm
{
    public string StudentAssessmentId { get; set; } = default!;
    public string GroupId { get; set; } = default!;
    public string GroupName { get; set; } = default!;
    public int TargetMonths { get; set; } = 12;
    public DateTime? InitialSubmittedAtUtc { get; set; }
    public DateTime? FinalAssessmentAvailableAtUtc { get; set; }
    public DateTime? FinalSelfSubmittedAtUtc { get; set; }
    public bool IsAvailableNow { get; set; }
    public bool IsLocked { get; set; }

    public List<Item> Ratings { get; set; } = new();

    public record Item(
        string SkillId,
        string SkillName,
        ImportanceLevel Importance,
        int InitialScore,
        int TargetScore,
        string? InitialNote,
        int? FinalScore,
        string? FinalReflectionNote)
    {
        public int? ProgressMade => FinalScore.HasValue ? FinalScore.Value - InitialScore : null;
        public int? GapToTarget => FinalScore.HasValue
            ? AssessmentWorkflowHelper.GetRemainingGapToTarget(TargetScore, FinalScore.Value)
            : null;
        public bool? AchievedTarget => FinalScore.HasValue ? FinalScore.Value >= TargetScore : null;
    }

    public static FinalSelfAssessmentVm From(StudentAssessment sa)
    {
        var availableAt = AssessmentWorkflowHelper.GetFinalSelfAssessmentAvailableAtUtc(sa);
        var isLocked = sa.Status == AssessmentStatus.Completed
                       || sa.Status == AssessmentStatus.FinalSentToStudent
                       || sa.ReviewedAtUtc.HasValue;

        return new FinalSelfAssessmentVm
        {
            StudentAssessmentId = sa.Id,
            GroupId = sa.AssessmentGroupId,
            GroupName = sa.AssessmentGroup.Name,
            TargetMonths = sa.AssessmentGroup.TargetMonths,
            InitialSubmittedAtUtc = sa.SubmittedAtUtc,
            FinalAssessmentAvailableAtUtc = availableAt,
            FinalSelfSubmittedAtUtc = sa.FinalSelfSubmittedAtUtc,
            IsAvailableNow = sa.SubmittedAtUtc.HasValue
                             && availableAt.HasValue
                             && DateTime.UtcNow >= availableAt.Value
                             && !sa.FinalSelfSubmittedAtUtc.HasValue
                             && !isLocked,
            IsLocked = isLocked,
            Ratings = sa.AssessmentGroup.Skills
                .OrderBy(s => s.DisplayOrder)
                .Select(s =>
                {
                    var rating = sa.Ratings.FirstOrDefault(r => r.SkillId == s.Id);
                    return new Item(
                        s.Id,
                        s.Name,
                        s.Importance,
                        rating?.Current ?? 1,
                        rating?.Target ?? 3,
                        rating?.StudentNote,
                        rating?.FinalSelfScore,
                        rating?.FinalReflectionNote);
                })
                .ToList()
        };
    }
}
