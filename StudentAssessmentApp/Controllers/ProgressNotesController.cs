using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;

namespace StudentAssessmentApp.Controllers;

/// <summary>
/// Step 2.X – Lets students add/delete progress notes on a submitted assessment
/// so that advisors can see them during interim and final reviews.
/// </summary>
[Authorize(Roles = "Student,Admin")]
public class ProgressNotesController : Controller
{
    private readonly IStudentProgressNoteService _notes;
    private readonly UserManager<ApplicationUser> _users;

    public ProgressNotesController(IStudentProgressNoteService notes, UserManager<ApplicationUser> users)
    {
        _notes = notes;
        _users = users;
    }

    /// <summary>Adds a new progress note via AJAX or regular POST.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string assessmentId, string? skillId, string note)
    {
        var userId = _users.GetUserId(User)!;
        try
        {
            var created = await _notes.AddNoteAsync(assessmentId, userId, skillId, note);

            // If the request is AJAX, return JSON; otherwise redirect back to dashboard.
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new
                {
                    success = true,
                    id = created.Id,
                    note = created.Note,
                    skillName = created.Skill?.Name,
                    dateAdded = created.DateAdded?.ToString("MMM d, yyyy")
                });
            }

            TempData["NoteAdded"] = true;
            return Redirect(Request.Headers["Referer"].ToString()
                            ?? Url.Action("Index", "StudentDashboard")!);
        }
        catch (Exception ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return Redirect(Request.Headers["Referer"].ToString()
                            ?? Url.Action("Index", "StudentDashboard")!);
        }
    }

    /// <summary>Soft-deletes a progress note.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string noteId, string returnAssessmentId)
    {
        var userId = _users.GetUserId(User)!;
        try
        {
            await _notes.DeleteNoteAsync(noteId, userId);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true });

            TempData["NoteDeleted"] = true;
        }
        catch (Exception ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
        }

        return Redirect(Request.Headers["Referer"].ToString()
                        ?? Url.Action("Index", "StudentDashboard")!);
    }
}
