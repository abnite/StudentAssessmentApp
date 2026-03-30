using System.ComponentModel.DataAnnotations;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.ViewModels;

public class SkillUpsertVm
{
    [Required]
    public string GroupId { get; set; } = default!;
    public List<Skill> Existing { get; set; } = new();
    public List<SkillRow> NewOrEditedSkills { get; set; } = new();
    public record SkillRow(string? Id, string Name, ImportanceLevel Importance);
}