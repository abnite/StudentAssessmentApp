using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Helpers;

public static class AssessmentWorkflowHelper
{
    public static int GetAssessmentPeriodMonths(AssessmentGroup? group)
        => group?.TargetMonths switch
        {
            <= 0 or null => 12,
            _ => group.TargetMonths
        };

    public static DateTime? GetAssessmentPeriodStartUtc(StudentAssessment sa)
        => sa.AssessmentGroup?.DateAdded
           ?? sa.DateAdded
           ?? sa.SubmittedAtUtc;

    public static DateTime? GetFinalSelfAssessmentAvailableAtUtc(StudentAssessment sa)
    {
        var periodStartUtc = GetAssessmentPeriodStartUtc(sa);
        if (!periodStartUtc.HasValue)
            return null;

        return periodStartUtc.Value.AddMonths(GetAssessmentPeriodMonths(sa.AssessmentGroup));
    }

    public static int GetRemainingGapToTarget(int targetScore, int achievedScore)
        => Math.Max(targetScore - achievedScore, 0);
}
