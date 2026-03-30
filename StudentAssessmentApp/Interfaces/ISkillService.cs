using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface ISkillService
{
    Task AddOrUpdateSkillAsync(string groupId, string? skillId, string name, ImportanceLevel importance, int displayOrder=0);
    Task RemoveSkillAsync(string groupId, string skillId);
    Task<IReadOnlyList<Skill>> ListByGroupAsync(string groupId);
}