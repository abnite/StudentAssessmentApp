using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class AssessmentGroupService : IAssessmentGroupService
{
    private readonly StudentAssesmentDbContext _db;

    public AssessmentGroupService(StudentAssesmentDbContext db)
    {

        _db = db;
    }

    public async Task<string> CreateGroupAsync(string advisorId, string name, string? description)
    {
        return await CreateGroupAsync(advisorId, name, description, 12); // Default to 12 months
    }

    public async Task<string> CreateGroupAsync(string advisorId, string name, string? description, int targetMonths)
    {
        var g = new AssessmentGroup
        {
            AdvisorId = advisorId,
            Name = name.Trim(),
            Description = description?.Trim(),
            TargetMonths = targetMonths
        };
        _db.AssessmentGroups.Add(g);
        await _db.SaveChangesAsync();
        return g.Id;
    }

    public async Task UpdateGroupAsync(string groupId, string name, string? description)
    {
        var g = await _db.AssessmentGroups.FindAsync(groupId)
                ?? throw new KeyNotFoundException("Group not found");
        g.Name = name.Trim();
        g.Description = description?.Trim();
        await _db.SaveChangesAsync();
    }

    public async Task<AssessmentGroup?> GetAsync(string groupId)
    {
        return await _db.AssessmentGroups
            .Include(x => x.Skills.Where(i=>i.IsDeleted==false).OrderBy(s => s.DisplayOrder))
            .FirstOrDefaultAsync(x => x.Id == groupId);
    }

    public async Task<IReadOnlyList<AssessmentGroup>> ListAdvisorGroupsAsync(string advisorId)
    {
        return await _db.AssessmentGroups
            .Where(x => x.AdvisorId == advisorId && !(x.IsDeleted ?? false) && !x.IsArchived)
            .OrderByDescending(x => x.DateAdded)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<AssessmentGroup>> ListArchivedGroupsAsync(string advisorId)
    {
        return await _db.AssessmentGroups
            .Where(x => x.AdvisorId == advisorId && !(x.IsDeleted ?? false) && x.IsArchived)
            .OrderByDescending(x => x.DateAdded ?? x.DateAdded)
            .ToListAsync();
    }

    public async Task ArchiveGroupAsync(string groupId)
    {
        var g = await _db.AssessmentGroups.FindAsync(groupId)
                ?? throw new KeyNotFoundException("Group not found");
        g.IsArchived = true;
        await _db.SaveChangesAsync();
    }

    public async Task UnarchiveGroupAsync(string groupId)
    {
        var g = await _db.AssessmentGroups.FindAsync(groupId)
                ?? throw new KeyNotFoundException("Group not found");
        g.IsArchived = false;
        await _db.SaveChangesAsync();
    }

    public async Task<bool> CanDeleteGroupAsync(string groupId)
    {
        // Check if any student has responded (submitted an assessment)
        var hasResponses = await _db.StudentAssessments
            .AnyAsync(sa => sa.AssessmentGroupId == groupId && 
                           sa.Status != AssessmentStatus.Draft);
        
        return !hasResponses;
    }

    public async Task DeleteGroupAsync(string groupId)
    {
        var canDelete = await CanDeleteGroupAsync(groupId);
        if (!canDelete)
        {
            throw new InvalidOperationException("Cannot delete group with student responses. Archive it instead.");
        }

        var g = await _db.AssessmentGroups.FindAsync(groupId)
                ?? throw new KeyNotFoundException("Group not found");
        
        // Soft delete
        g.IsDeleted = true;
        await _db.SaveChangesAsync();
    }
}