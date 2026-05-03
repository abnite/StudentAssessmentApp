using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class DashboardVm
{
    // Totals
    public int TotalGroups { get; set; }
    public int TotalPending { get; set; }
    public int TotalCompleted { get; set; }

    public int SkillsCount { get; set; }

    // Skills count per assessment group
    public Dictionary<string, int> SkillsCountByGroupId { get; set; } = new();

    // Top (latest) lists
    public List<AssessmentGroup> GroupsTop { get; set; } = new();
    public List<StudentAssessment> PendingTop { get; set; } = new();

    // Existing for compatibility (you can remove later if unused)
    public List<AssessmentGroup> Groups { get; set; } = new();
    public List<StudentAssessment> PendingReviews { get; set; } = new();

    public static DashboardVm From(IEnumerable<AssessmentGroup> groups, IEnumerable<StudentAssessment> pending, int totalPending, int totalCompleted, int take = 5)
    {
        var gList = groups.ToList();
        var pList = pending.ToList();

        var perGroup = gList.ToDictionary(
            g => g.Id,
            g => g.Skills?.Count ?? 0
        );

        return new DashboardVm
        {
            TotalGroups = gList.Count,
            TotalPending = totalPending,
            TotalCompleted = totalCompleted,

            SkillsCount = perGroup.Values.Sum(),

            SkillsCountByGroupId = perGroup,

            // latest by created/added date (fallback name sort if null)
            GroupsTop = gList
                .OrderByDescending(g => g.DateAdded ?? DateTime.MinValue)
                .ThenBy(g => g.Name)
                .Take(take)
                .ToList(),

            // latest pending by submitted date, then added
            PendingTop = pList
                .OrderByDescending(sa => sa.SubmittedAtUtc ?? sa.DateAdded ?? DateTime.MinValue)
                .ThenBy(sa => sa.AssessmentGroup!.Name)
                .Take(take)
                .ToList(),

            // keep originals (if other pages still use them)
            Groups = gList,
            PendingReviews = pList
        };
    }
}