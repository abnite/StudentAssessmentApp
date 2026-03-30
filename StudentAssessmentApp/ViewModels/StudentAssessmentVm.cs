using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class StudentAssessmentVm
{
    public string StudentAssessmentId { get; set; } = default!;
    public string GroupId { get; set; } = default!;
    public string GroupName { get; set; } = default!;
    public int TargetMonths { get; set; } = 12;
    public List<Item> Ratings { get; set; } = new();

    public record Item(string SkillId, string SkillName, ImportanceLevel Importance, int Current, int Target, string? Note);

    public static StudentAssessmentVm From(StudentAssessment sa)
    {
        return new StudentAssessmentVm
        {
            StudentAssessmentId = sa.Id,
            GroupId = sa.AssessmentGroupId,
            GroupName = sa.AssessmentGroup.Name,
            TargetMonths = sa.AssessmentGroup.TargetMonths,
            Ratings = sa.AssessmentGroup.Skills
                .OrderBy(s=>s.DisplayOrder)
                .Select(s => {
                    var r = sa.Ratings.FirstOrDefault(x=>x.SkillId==s.Id);
                    return new Item(s.Id, s.Name, s.Importance, r?.Current ?? 1, r?.Target ?? 3, r?.StudentNote);
                }).ToList()
        };
    }
}