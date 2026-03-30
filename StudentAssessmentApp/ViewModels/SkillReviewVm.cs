using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class SkillReviewVm
{
    public string GroupId { get; set; } = default!;
    public List<Skill> Skills { get; set; } = new();
}