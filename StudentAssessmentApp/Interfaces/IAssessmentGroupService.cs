using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface IAssessmentGroupService
{
    Task<string> CreateGroupAsync(string advisorId, string name, string? description);
    Task<string> CreateGroupAsync(string advisorId, string name, string? description, int targetMonths);
    Task UpdateGroupAsync(string groupId, string name, string? description);
    Task<AssessmentGroup?> GetAsync(string groupId);
    Task<IReadOnlyList<AssessmentGroup>> ListAdvisorGroupsAsync(string advisorId);
    Task<IReadOnlyList<AssessmentGroup>> ListArchivedGroupsAsync(string advisorId);
    Task ArchiveGroupAsync(string groupId);
    Task UnarchiveGroupAsync(string groupId);
    Task<bool> CanDeleteGroupAsync(string groupId);
    Task DeleteGroupAsync(string groupId);
}