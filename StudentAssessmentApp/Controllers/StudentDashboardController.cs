using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;
using StudentAssessmentApp.ViewModels;

namespace StudentAssessmentApp.Controllers;

[Authorize(Roles = "Student,Admin")]
public class StudentDashboardController : Controller
{
    private readonly IStudentAssessmentService _assess;
    private readonly UserManager<ApplicationUser> _users;
    private readonly StudentAssesmentDbContext _db;

    public StudentDashboardController(
        IStudentAssessmentService assess,
        UserManager<ApplicationUser> users,
        StudentAssesmentDbContext db)
    {
        _assess = assess;
        _users  = users;
        _db     = db;
    }

    // ── Dashboard — fast: counts + 3 previews per bucket ─────────────────────

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user   = await _users.GetUserAsync(User) ?? throw new UnauthorizedAccessException();
        var userId = user.Id;
        var email  = user.Email ?? string.Empty;

        // Orphan attachment (first-login housekeeping)
        var orphan = await _db.StudentAssessments
            .Where(sa => sa.StudentId == null && (sa.IsDeleted != true))
            .ToListAsync();
        if (orphan.Any())
        {
            foreach (var sa in orphan) sa.StudentId = userId;
            await _db.SaveChangesAsync();
        }

        // Fast dashboard data — counts + top-3 previews
        var data = await _assess.GetDashboardDataAsync(userId, previewCount: 3);
        var vm   = StudentDashboardVm.From(userId, $"{user.FirstName} {user.LastName}".Trim(), data);

        // Pending invitations
        var now = DateTime.UtcNow;
        vm.PendingInvitations = await _db.Invitations
            .Include(i => i.AssessmentGroup)
            .Where(i => i.Email == email
                     && i.Status == InvitationStatus.Pending
                     && i.ExpiresAtUtc > now
                     && (i.IsDeleted != true))
            .OrderBy(i => i.ExpiresAtUtc)
            .Select(i => new StudentDashboardVm.PendingInvite
            {
                GroupId      = i.AssessmentGroupId,
                GroupName    = i.AssessmentGroup!.Name,
                Token        = i.Token,
                ExpiresAtUtc = i.ExpiresAtUtc
            })
            .ToListAsync();

        return View(vm);
    }

    // ── My Assessments — full paginated list ──────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> MyAssessments(string? status, int page = 1)
    {
        var user = await _users.GetUserAsync(User) ?? throw new UnauthorizedAccessException();

        const int pageSize = 10;
        var (items, total) = await _assess.ListPagedForStudentAsync(
            user.Id, status, page, pageSize);

        var vm = new MyAssessmentsVm
        {
            StudentName = $"{user.FirstName} {user.LastName}".Trim(),
            StatusGroup = status,
            Page        = page,
            PageSize    = pageSize,
            TotalCount  = total,
            Items       = items.Select(StudentDashboardVm.ToItem).ToList()
        };

        return View(vm);
    }

    // ── Legacy action (kept for backwards compat) ─────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Index1()
    {
        var user = await _users.GetUserAsync(User);
        var list = await _assess.ListForStudentAsync(user!.Id);
        var vm   = StudentDashboardVm.From(user.Id, user.FirstName + " " + user.LastName, list);
        return View(vm);
    }
}
