using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class StudentProgressNoteService : IStudentProgressNoteService
{
    private readonly StudentAssesmentDbContext _db;

    public StudentProgressNoteService(StudentAssesmentDbContext db) => _db = db;

    public async Task<IReadOnlyList<StudentProgressNote>> GetNotesAsync(string studentAssessmentId)
    {
        return await _db.StudentProgressNotes
            .AsNoTracking()
            .Include(n => n.Skill)
            .Where(n => n.StudentAssessmentId == studentAssessmentId && (n.IsDeleted != true))
            .OrderByDescending(n => n.DateAdded)
            .ToListAsync();
    }

    public async Task<StudentProgressNote> AddNoteAsync(
        string studentAssessmentId,
        string studentId,
        string? skillId,
        string note)
    {
        if (string.IsNullOrWhiteSpace(note)) throw new ArgumentException("Note cannot be empty.");

        // Verify the student owns this assessment and it is past Draft (i.e. Submitted)
        var sa = await _db.StudentAssessments
                          .FirstOrDefaultAsync(x => x.Id == studentAssessmentId && (x.IsDeleted != true))
                 ?? throw new KeyNotFoundException("Student assessment not found.");

        if (sa.StudentId != studentId)
            throw new UnauthorizedAccessException("You do not own this assessment.");

        if (sa.Status == AssessmentStatus.Draft)
            throw new InvalidOperationException("Notes can only be added after the assessment is submitted.");

        if (sa.FinalSelfSubmittedAtUtc.HasValue || sa.Status == AssessmentStatus.Completed || sa.Status == AssessmentStatus.FinalSentToStudent)
            throw new InvalidOperationException("Progress notes can no longer be changed after the final self-assessment has been submitted.");

        // Validate optional skill belongs to the same group
        if (skillId != null)
        {
            var skillExists = await _db.Skills
                .AnyAsync(s => s.Id == skillId && s.AssessmentGroupId == sa.AssessmentGroupId && (s.IsDeleted != true));
            if (!skillExists)
                throw new KeyNotFoundException("Skill not found in this assessment group.");
        }

        var progressNote = new StudentProgressNote
        {
            StudentAssessmentId = studentAssessmentId,
            SkillId = skillId,
            Note = note.Trim()
        };

        _db.StudentProgressNotes.Add(progressNote);
        await _db.SaveChangesAsync();
        return progressNote;
    }

    public async Task DeleteNoteAsync(string noteId, string studentId)
    {
        var note = await _db.StudentProgressNotes
            .Include(n => n.StudentAssessment)
            .FirstOrDefaultAsync(n => n.Id == noteId && (n.IsDeleted != true))
            ?? throw new KeyNotFoundException("Note not found.");

        if (note.StudentAssessment.StudentId != studentId)
            throw new UnauthorizedAccessException("You do not own this note.");

        if (note.StudentAssessment.FinalSelfSubmittedAtUtc.HasValue
            || note.StudentAssessment.Status == AssessmentStatus.Completed
            || note.StudentAssessment.Status == AssessmentStatus.FinalSentToStudent)
            throw new InvalidOperationException("Progress notes can no longer be changed after the final self-assessment has been submitted.");

        note.IsDeleted = true;
        note.DateDeleted = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }
}
