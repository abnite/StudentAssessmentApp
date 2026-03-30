using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.ViewModels;

namespace StudentAssessmentApp.Controllers;
[Authorize(Roles="Student")]
public class StudentAssessmentsController : Controller
{
    private readonly IStudentAssessmentService _svc;
    private readonly StudentAssesmentDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public StudentAssessmentsController(IStudentAssessmentService svc, StudentAssesmentDbContext db, UserManager<ApplicationUser> users)
    { _svc = svc; _db = db; _users = users; }

    [HttpGet]
    public async Task<IActionResult> Assess(string groupId)
    {
        var studentId = _users.GetUserId(User)!;
        var assessmentId = await _svc.EnsureStudentAssessmentAsync(studentId, groupId);
        var sa = await _db.StudentAssessments
            .Include(x => x.AssessmentGroup).ThenInclude(g => g.Skills.Where(i=>i.IsDeleted==false))
            .Include(x => x.Ratings)
            .FirstAsync(x => x.Id == assessmentId);
        var vm = StudentAssessmentVm.From(sa);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRating(StudentAssessmentVm vm)
    {
        foreach (var r in vm.Ratings)
            await _svc.UpsertRatingAsync(vm.StudentAssessmentId, r.SkillId, r.Current, r.Target, r.Note);
        TempData["Saved"] = true;
        return RedirectToAction(nameof(Assess), new { groupId = vm.GroupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(string studentAssessmentId)
    {
        await _svc.SubmitAsync(studentAssessmentId);
        return View("Submitted");
    }
}
