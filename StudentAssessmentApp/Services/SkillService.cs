using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class SkillService : ISkillService
{
    private readonly StudentAssesmentDbContext _db;
    public SkillService(StudentAssesmentDbContext db) 
    {
        _db = db;
    }

    public async Task AddOrUpdateSkillAsync(string groupId, string? skillId, string name, ImportanceLevel importance, int displayOrder=0)
    {
        if (string.IsNullOrWhiteSpace(skillId))
        {
            _db.Skills.Add(new Skill {
                AssessmentGroupId = groupId, Name = name.Trim(),
                Importance = importance, DisplayOrder = displayOrder
            });
        }
        else
        {
            var s = await _db.Skills.FirstOrDefaultAsync(x => x.Id == skillId && x.AssessmentGroupId == groupId)
                    ?? throw new KeyNotFoundException("Skill not found");
            s.Name = name.Trim();
            s.Importance = importance;
            s.DisplayOrder = displayOrder;
        }
        await _db.SaveChangesAsync();
    }

    public async Task RemoveSkillAsync(string groupId, string skillId)
    {
        var s = await _db.Skills.FirstOrDefaultAsync(x => x.Id == skillId && x.AssessmentGroupId == groupId)
                ?? throw new KeyNotFoundException("Skill not found");
        s.IsDeleted = true; 
        s.DateDeleted = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Skill>> ListByGroupAsync(string groupId)
    {
        return await _db.Skills.Where(x => x.AssessmentGroupId == groupId && !(x.IsDeleted ?? false))
            .OrderBy(x => x.DisplayOrder).ToListAsync();
    }
}
