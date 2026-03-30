using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface IStudentProgressNoteService
{
    /// <summary>Returns all progress notes for a given student assessment, newest first.</summary>
    Task<IReadOnlyList<StudentProgressNote>> GetNotesAsync(string studentAssessmentId);

    /// <summary>
    /// Adds a progress note. The student must own the assessment.
    /// </summary>
    Task<StudentProgressNote> AddNoteAsync(string studentAssessmentId, string studentId, string? skillId, string note);

    /// <summary>Deletes a progress note. The student must own it.</summary>
    Task DeleteNoteAsync(string noteId, string studentId);
}
