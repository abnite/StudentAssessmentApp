using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Helpers;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class StudentDashboardVm
{
    public string StudentId { get; set; } = default!;
    public string? StudentName { get; set; }

    // ── Counts (always accurate, from COUNT queries) ──────────────────────────
    public int DraftCount { get; set; }
    public int SubmittedCount { get; set; }    // "Under Review" bucket
    public int CompletedCount { get; set; }    // Released results

    // ── Previews (capped at previewCount, usually 3) ──────────────────────────
    public List<Item> Drafts { get; set; } = new();
    public List<Item> UnderReview { get; set; } = new();
    public List<Item> Completed { get; set; } = new();
    public List<Item> UpcomingMeetings { get; set; } = new();
    public List<PendingInvite> PendingInvitations { get; set; } = new();

    // How many are hidden behind "View All"
    public int DraftHidden       => Math.Max(0, DraftCount       - Drafts.Count);
    public int UnderReviewHidden => Math.Max(0, SubmittedCount   - UnderReview.Count);
    public int CompletedHidden   => Math.Max(0, CompletedCount   - Completed.Count);

    public class PendingInvite
    {
        public string GroupId { get; set; } = default!;
        public string GroupName { get; set; } = default!;
        public string Token { get; set; } = default!;
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class Item
    {
        public string AssessmentId { get; set; } = default!;
        public string GroupId { get; set; } = default!;
        public string GroupName { get; set; } = default!;
        public AssessmentStatus Status { get; set; }
        public DateTime? SubmittedAtUtc { get; set; }
        public DateTime? ProposedMeetingUtc { get; set; }
        public string? AdvisorName { get; set; }
        public DateTime? FinalSelfSubmittedAtUtc { get; set; }
        public DateTime? FinalAssessmentAvailableAtUtc { get; set; }
        public bool FinalSelfAssessmentAvailable { get; set; }
        public bool FinalSelfAssessmentSubmitted { get; set; }

        // ── Final results ──────────────────────────────────────────────────────
        public bool FinalReleasedToStudent { get; set; }
        public int TotalSkills { get; set; }
        public int ScoredSkills { get; set; }
        public int MetTargetCount { get; set; }
        public bool AllScored => ScoredSkills > 0 && ScoredSkills == TotalSkills;
        public bool AnyScored => ScoredSkills > 0;

        // ── Interim results ────────────────────────────────────────────────────
        public bool InterimReleasedToStudent { get; set; }
        public DateTime? InterimSentAtUtc { get; set; }
        public int InterimScoredSkills { get; set; }

        // ── Progress notes ─────────────────────────────────────────────────────
        public int ProgressNoteCount { get; set; }
        public bool CanAddProgressNotes => Status != AssessmentStatus.Draft
                                           && !FinalSelfAssessmentSubmitted
                                           && Status != AssessmentStatus.Completed
                                           && Status != AssessmentStatus.FinalSentToStudent;
        public bool CanStartFinalSelfAssessment => FinalSelfAssessmentAvailable
                                                   && !FinalSelfAssessmentSubmitted
                                                   && Status != AssessmentStatus.Completed
                                                   && Status != AssessmentStatus.FinalSentToStudent;
        public bool CanViewComparison => FinalSelfAssessmentSubmitted
                                         || Status == AssessmentStatus.FinalInProgress
                                         || Status == AssessmentStatus.Completed
                                         || Status == AssessmentStatus.FinalSentToStudent;

        // ── Status display ─────────────────────────────────────────────────────
        public string StatusLabel => Status switch
        {
            AssessmentStatus.Draft when !SubmittedAtUtc.HasValue => "Initial Self-Assessment In Progress",
            AssessmentStatus.Submitted when CanStartFinalSelfAssessment => "Final Self-Assessment Ready",
            AssessmentStatus.Submitted => "Assessment Period In Progress",
            AssessmentStatus.InterimInProgress when CanStartFinalSelfAssessment => "Final Self-Assessment Ready",
            AssessmentStatus.InterimInProgress => "Interim Review Started",
            AssessmentStatus.InterimCompleted when CanStartFinalSelfAssessment => "Final Self-Assessment Ready",
            AssessmentStatus.InterimCompleted => "Interim Review Ready",
            AssessmentStatus.InterimSentToStudent when CanStartFinalSelfAssessment => "Final Self-Assessment Ready",
            AssessmentStatus.InterimSentToStudent => "Interim Results Available",
            AssessmentStatus.FinalSelfAssessmentSubmitted => "Awaiting Advisor Review",
            AssessmentStatus.FinalInProgress => "Final Review In Progress",
            AssessmentStatus.Completed => "Results Pending Release",
            AssessmentStatus.FinalSentToStudent => "Final Results Released",
            _ => Status.ToString()
        };

        public string StatusColour => Status switch
        {
            AssessmentStatus.Draft => "#0891b2",
            AssessmentStatus.Submitted when CanStartFinalSelfAssessment => "#b45309",
            AssessmentStatus.Submitted => "#d97706",
            AssessmentStatus.InterimInProgress when CanStartFinalSelfAssessment => "#b45309",
            AssessmentStatus.InterimInProgress or
            AssessmentStatus.InterimCompleted => "#059669",
            AssessmentStatus.InterimSentToStudent when CanStartFinalSelfAssessment => "#b45309",
            AssessmentStatus.InterimSentToStudent => "#0e7490",
            AssessmentStatus.FinalSelfAssessmentSubmitted => "#7c2d12",
            AssessmentStatus.FinalInProgress => "#2563eb",
            AssessmentStatus.Completed => "#92400e",
            AssessmentStatus.FinalSentToStudent => "#065f46",
            _ => "#6b7280"
        };

        /// <summary>20% opacity background version of StatusColour for the pill background.</summary>
        public string StatusColour20 => Status switch
        {
            AssessmentStatus.Draft => "#e0f9fe",
            AssessmentStatus.Submitted when CanStartFinalSelfAssessment => "#ffedd5",
            AssessmentStatus.Submitted => "#fef3c7",
            AssessmentStatus.InterimInProgress when CanStartFinalSelfAssessment => "#ffedd5",
            AssessmentStatus.InterimInProgress or
            AssessmentStatus.InterimCompleted => "#d1fae5",
            AssessmentStatus.InterimSentToStudent when CanStartFinalSelfAssessment => "#ffedd5",
            AssessmentStatus.InterimSentToStudent => "#ccf2f4",
            AssessmentStatus.FinalSelfAssessmentSubmitted => "#ffedd5",
            AssessmentStatus.FinalInProgress => "#dbeafe",
            AssessmentStatus.Completed => "#fef3c7",
            AssessmentStatus.FinalSentToStudent => "#d1fae5",
            _ => "#f3f4f6"
        };
    }

    // ── Factory from StudentDashboardData (fast path) ─────────────────────────
    public static StudentDashboardVm From(
        string studentId, string? studentName, StudentDashboardData data)
    {
        var vm = new StudentDashboardVm
        {
            StudentId      = studentId,
            StudentName    = studentName,
            DraftCount     = data.DraftCount,
            SubmittedCount = data.UnderReviewCount,
            CompletedCount = data.CompletedCount,
            Drafts         = data.DraftPreview.Select(ToItem).ToList(),
            UnderReview    = data.UnderReviewPreview.Select(ToItem).ToList(),
            Completed      = data.CompletedPreview.Select(ToItem).ToList(),
            UpcomingMeetings = data.UpcomingMeetings.Select(ToItem).ToList()
        };
        return vm;
    }

    // ── Legacy factory (still used by Index1) ─────────────────────────────────
    public static StudentDashboardVm From(
        string studentId, string? studentName, IEnumerable<StudentAssessment> list)
    {
        var vm = new StudentDashboardVm { StudentId = studentId, StudentName = studentName };
        var all = list.ToList();

        var now = DateTime.UtcNow;
        foreach (var sa in all)
        {
            var item = ToItem(sa);
            switch (sa.Status)
            {
                case AssessmentStatus.Draft:
                    vm.Drafts.Add(item); break;
                case AssessmentStatus.FinalSentToStudent:
                    vm.Completed.Add(item); break;
                default:
                    vm.UnderReview.Add(item); break;
            }
            if (sa.ProposedMeetingUtc.HasValue && sa.ProposedMeetingUtc.Value >= now)
                vm.UpcomingMeetings.Add(item);
        }

        vm.DraftCount     = vm.Drafts.Count;
        vm.SubmittedCount = vm.UnderReview.Count;
        vm.CompletedCount = vm.Completed.Count;
        return vm;
    }

    public static Item ToItem(StudentAssessment sa)
    {
        var ratings   = sa.Ratings?.ToList() ?? new();
        var finalAvailableAtUtc = AssessmentWorkflowHelper.GetFinalSelfAssessmentAvailableAtUtc(sa);
        var finalAvailableNow = sa.SubmittedAtUtc.HasValue
                                && finalAvailableAtUtc.HasValue
                                && DateTime.UtcNow >= finalAvailableAtUtc.Value
                                && !sa.FinalSelfSubmittedAtUtc.HasValue
                                && sa.Status != AssessmentStatus.Completed
                                && sa.Status != AssessmentStatus.FinalSentToStudent;

        return new Item
        {
            AssessmentId       = sa.Id,
            GroupId            = sa.AssessmentGroupId,
            GroupName          = sa.AssessmentGroup?.Name ?? "Assessment",
            Status             = sa.Status,
            SubmittedAtUtc     = sa.SubmittedAtUtc,
            ProposedMeetingUtc = sa.ProposedMeetingUtc,
            AdvisorName        = $"{sa.AssessmentGroup?.Advisor?.FirstName} {sa.AssessmentGroup?.Advisor?.LastName}".Trim(),
            FinalSelfSubmittedAtUtc   = sa.FinalSelfSubmittedAtUtc,
            FinalAssessmentAvailableAtUtc = finalAvailableAtUtc,
            FinalSelfAssessmentAvailable = finalAvailableNow,
            FinalSelfAssessmentSubmitted = sa.FinalSelfSubmittedAtUtc.HasValue,
            FinalReleasedToStudent   = sa.FinalSentAtUtc.HasValue,
            TotalSkills              = ratings.Count,
            ScoredSkills             = sa.FinalSentAtUtc.HasValue ? ratings.Count(r => r.AdvisorScore.HasValue) : 0,
            MetTargetCount           = sa.FinalSentAtUtc.HasValue
                                        ? ratings.Count(r => r.AdvisorScore.HasValue && r.AdvisorScore.Value >= r.Target) : 0,
            InterimReleasedToStudent = sa.InterimSentAtUtc.HasValue,
            InterimSentAtUtc         = sa.InterimSentAtUtc,
            InterimScoredSkills      = sa.InterimSentAtUtc.HasValue ? ratings.Count(r => r.InterimAdvisorScore.HasValue) : 0,
            ProgressNoteCount        = sa.ProgressNotes?.Count(n => n.IsDeleted != true) ?? 0
        };
    }
}

// ── VM for My Assessments full paginated page ─────────────────────────────────
public class MyAssessmentsVm
{
    public string? StudentName { get; set; }
    public string? StatusGroup { get; set; }    // "draft" | "underreview" | "completed" | null
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;

    public List<StudentDashboardVm.Item> Items { get; set; } = new();
}
