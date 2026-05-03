using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;
using StudentAssessmentApp.ViewModels;

namespace StudentAssessmentApp.Controllers;
[Authorize(Roles="Student,Admin")]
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

        if (sa.StudentId != studentId && !User.IsInRole("Admin"))
            return Forbid();

        if (sa.Status != AssessmentStatus.Draft)
            return RedirectToAction(nameof(Comparison), new { id = sa.Id });

        var vm = StudentAssessmentVm.From(sa);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRating(StudentAssessmentVm vm)
    {
        var studentId = _users.GetUserId(User)!;
        foreach (var r in vm.Ratings)
            await _svc.UpsertRatingAsync(vm.StudentAssessmentId, studentId, r.SkillId, r.Current, r.Target, r.Note);
        TempData["Saved"] = true;
        return RedirectToAction(nameof(Assess), new { groupId = vm.GroupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(string studentAssessmentId)
    {
        var studentId = _users.GetUserId(User)!;
        await _svc.SubmitAsync(studentAssessmentId, studentId);
        return View("Submitted");
    }

    [HttpGet]
    public async Task<IActionResult> FinalAssess(string id)
    {
        var studentId = _users.GetUserId(User)!;
        var sa = await _svc.GetAsync(id);
        if (sa == null) return NotFound();
        if (!User.IsInRole("Admin") && sa.StudentId != studentId) return Forbid();

        if (sa.SubmittedAtUtc == null || sa.Status == AssessmentStatus.Draft)
        {
            TempData["ErrorMessage"] = "Submit the initial self-assessment before completing the final self-assessment.";
            return RedirectToAction(nameof(Assess), new { groupId = sa.AssessmentGroupId });
        }

        if (sa.FinalSelfSubmittedAtUtc.HasValue || sa.Status == AssessmentStatus.Completed || sa.Status == AssessmentStatus.FinalSentToStudent)
            return RedirectToAction(nameof(Comparison), new { id });

        return View(FinalSelfAssessmentVm.From(sa));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFinalAssessment(FinalSelfAssessmentVm vm)
    {
        try
        {
            var studentId = _users.GetUserId(User)!;
            foreach (var r in vm.Ratings)
            {
                await _svc.UpsertFinalSelfRatingAsync(
                    vm.StudentAssessmentId,
                    studentId,
                    r.SkillId,
                    r.FinalScore ?? r.InitialScore,
                    r.FinalReflectionNote);
            }

            TempData["Saved"] = true;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(FinalAssess), new { id = vm.StudentAssessmentId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitFinalAssessment(FinalSelfAssessmentVm vm)
    {
        try
        {
            var studentId = _users.GetUserId(User)!;
            foreach (var r in vm.Ratings)
            {
                await _svc.UpsertFinalSelfRatingAsync(
                    vm.StudentAssessmentId,
                    studentId,
                    r.SkillId,
                    r.FinalScore ?? r.InitialScore,
                    r.FinalReflectionNote);
            }

            await _svc.SubmitFinalSelfAssessmentAsync(vm.StudentAssessmentId, studentId);
            TempData["FinalSubmitted"] = true;
            return RedirectToAction(nameof(Comparison), new { id = vm.StudentAssessmentId });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(FinalAssess), new { id = vm.StudentAssessmentId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Comparison(string id)
    {
        var studentId = _users.GetUserId(User)!;
        var sa = await _svc.GetAsync(id);
        if (sa == null) return NotFound();
        if (!User.IsInRole("Admin") && sa.StudentId != studentId) return Forbid();

        return View(AssessmentComparisonVm.From(sa));
    }
}
