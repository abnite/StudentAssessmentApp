using StudentAssessmentApp.Helpers;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class ReviewVm
{
    public string StudentAssessmentId { get; set; } = default!;
    public string StudentName { get; set; } = default!;
    public string GroupName { get; set; } = default!;
    public int TargetMonths { get; set; } = 12;
    public DateTime? SubmittedAtUtc { get; set; }   // BUG FIX #1: was never populated
    public DateTime? FinalSelfSubmittedAtUtc { get; set; }

    // ── Shared ────────────────────────────────────────────────────────────────
    public List<Row> Ratings { get; set; } = new();
    public bool IsInterim { get; set; } = false;
    public AssessmentStatus AssessmentStatus { get; set; }
    public bool IsLocked => AssessmentStatus == StudentAssessmentApp.Models.AssessmentStatus.Completed
                            || AssessmentStatus == StudentAssessmentApp.Models.AssessmentStatus.FinalSentToStudent
                            || ReviewedAtUtc.HasValue;
    public bool FinalSelfAssessmentSubmitted => FinalSelfSubmittedAtUtc.HasValue;

    // ── Final review (Step 3) ─────────────────────────────────────────────────
    public string? OverallComments { get; set; }
    /// <summary>Keyed by SkillId (standardised). BUG FIX #4: was keyed by skill name.</summary>
    public Dictionary<string, string> PerSkillNotes { get; set; } = new();
    public List<AdvisorScoreInput> AdvisorScores { get; set; } = new();
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? FinalSentAtUtc { get; set; }

    // ── Interim review (Step 2.1) ─────────────────────────────────────────────
    public string? InterimOverallComments { get; set; }
    /// <summary>Separate from PerSkillNotes. BUG FIX #2: was sharing PerSkillNotes dict.</summary>
    public Dictionary<string, string> InterimPerSkillNotes { get; set; } = new();
    public List<AdvisorScoreInput> InterimAdvisorScores { get; set; } = new();
    public DateTime? InterimReviewedAtUtc { get; set; }
    public DateTime? InterimSentAtUtc { get; set; }

    // ── Student progress notes (Step 2.X) ────────────────────────────────────
    // BUG FIX #3: these were never surfaced in the VM at all
    public List<ProgressNoteItem> ProgressNotes { get; set; } = new();

    // ── Records / nested types ────────────────────────────────────────────────
    public record Row(
        string SkillId,
        string SkillName,
        ImportanceLevel Importance,
        int Current,
        int Target,
        string? StudentNote,       // original self-rating note (set at submission time)
        int? FinalSelfScore,
        string? FinalReflectionNote,
        int? AdvisorScore,
        int? InterimAdvisorScore)
    {
        public int? ProgressMade => FinalSelfScore.HasValue ? FinalSelfScore.Value - Current : null;
        public int? GapToTarget => FinalSelfScore.HasValue
            ? AssessmentWorkflowHelper.GetRemainingGapToTarget(Target, FinalSelfScore.Value)
            : null;
        public bool? TargetAchieved => FinalSelfScore.HasValue ? FinalSelfScore.Value >= Target : null;
    }

    public record ProgressNoteItem(
        string Id,
        string Note,
        string? SkillId,
        string? SkillName,
        DateTime? DateAdded);

    public class AdvisorScoreInput
    {
        public string SkillId { get; set; } = default!;
        public int? Score { get; set; }
    }

    public static ReviewVm From(StudentAssessment sa)
    {
        var finalFb   = sa.Feedbacks.FirstOrDefault(f => f.Stage == FeedbackStage.Final   && f.IsDeleted != true);
        var interimFb = sa.Feedbacks.FirstOrDefault(f => f.Stage == FeedbackStage.Interim && f.IsDeleted != true);

        var vm = new ReviewVm
        {
            StudentAssessmentId  = sa.Id,
            StudentName          = $"{sa.Student?.FirstName ?? "Student"} {sa.Student?.LastName ?? ""}".Trim(),
            GroupName            = sa.AssessmentGroup.Name,
            TargetMonths         = sa.AssessmentGroup.TargetMonths,
            SubmittedAtUtc       = sa.SubmittedAtUtc,  // BUG FIX #1
            FinalSelfSubmittedAtUtc = sa.FinalSelfSubmittedAtUtc,
            AssessmentStatus     = sa.Status,
            InterimReviewedAtUtc = sa.InterimReviewedAtUtc,
            InterimSentAtUtc     = sa.InterimSentAtUtc,
            ReviewedAtUtc        = sa.ReviewedAtUtc,
            FinalSentAtUtc       = sa.FinalSentAtUtc,
            Ratings              = sa.Ratings
                .Join(sa.AssessmentGroup.Skills,
                      r => r.SkillId, s => s.Id,
                      (r, s) => new Row(
                          r.SkillId, s.Name, s.Importance,
                          r.Current, r.Target, r.StudentNote,
                          r.FinalSelfScore, r.FinalReflectionNote,
                          r.AdvisorScore, r.InterimAdvisorScore))
                .ToList()
        };

        // BUG FIX #4: standardise key to SkillId in both directions
        if (finalFb != null)
        {
            vm.OverallComments = finalFb.OverallComments;
            vm.PerSkillNotes   = finalFb.PerSkillNotes
                .ToDictionary(k => k.Key, v => v.Value);
        }

        // BUG FIX #2: load interim per-skill notes into their own property
        if (interimFb != null)
        {
            vm.InterimOverallComments = interimFb.OverallComments;
            vm.InterimPerSkillNotes   = interimFb.PerSkillNotes
                .ToDictionary(k => k.Key, v => v.Value);
        }

        vm.AdvisorScores = vm.Ratings
            .Select(r => new AdvisorScoreInput { SkillId = r.SkillId, Score = r.AdvisorScore })
            .ToList();

        vm.InterimAdvisorScores = vm.Ratings
            .Select(r => new AdvisorScoreInput { SkillId = r.SkillId, Score = r.InterimAdvisorScore })
            .ToList();

        // BUG FIX #3: surface the separate StudentProgressNote records
        vm.ProgressNotes = sa.ProgressNotes?
            .Where(n => n.IsDeleted != true)
            .OrderByDescending(n => n.DateAdded)
            .Select(n => new ProgressNoteItem(n.Id, n.Note, n.SkillId, n.Skill?.Name, n.DateAdded))
            .ToList() ?? new();

        return vm;
    }
}
