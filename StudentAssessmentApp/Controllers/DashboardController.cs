using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.ApplicationClass;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;
using StudentAssessmentApp.ViewModels;

namespace StudentAssessmentApp.Controllers;

[Authorize(Roles = "Advisor,Admin")]
public class DashboardController : Controller
{
    private readonly IAssessmentGroupService _groups;
    private readonly IStudentAssessmentService _assessments;
    private readonly UserManager<ApplicationUser> _users;
    private readonly StudentAssesmentDbContext _db;

    public DashboardController(IAssessmentGroupService groups, IStudentAssessmentService assessments,
        UserManager<ApplicationUser> users, StudentAssesmentDbContext db)
    {
        _groups = groups;
        _assessments = assessments;
        _users = users;
        _db = db;

    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        //var isAdmin = User.IsInRole("Admin");

        var isAdmin = await _users.IsInRoleAsync(user, "Admin");

        var advisorId = _users.GetUserId(User);
        var isAdvisor = await _users.IsInRoleAsync(user, "Advisor");
        // var groups = await _groups.ListAdvisorGroupsAsync(advisorId);
        //var pending = await _assessments.ListPendingForAdvisorAsync(advisorId);

        // Groups — capped at 100 for the dashboard overview; full list available via Groups page
        IEnumerable<AssessmentGroup> groups = isAdmin
            ? await _db.AssessmentGroups
                .AsNoTracking()
                .Where(g => g.IsDeleted != true)
                .OrderByDescending(g => g.DateAdded)
                .Take(100)
                .ToListAsync()
            : await _db.AssessmentGroups
                .AsNoTracking()
                .Where(g => g.AdvisorId == user.Id && g.IsDeleted != true)
                .OrderByDescending(g => g.DateAdded)
                .Take(100)
                .ToListAsync();

        // Pending/completed statuses for accurate totals
        var pendingStatuses = new[]
        {
            AssessmentStatus.Submitted,
            AssessmentStatus.InterimInProgress,
            AssessmentStatus.InterimCompleted,
            AssessmentStatus.InterimSentToStudent,
            AssessmentStatus.FinalSelfAssessmentSubmitted,
            AssessmentStatus.FinalInProgress
        };

        var completedStatuses = new[]
        {
            AssessmentStatus.Completed,
            AssessmentStatus.FinalSentToStudent
        };

        // Base query scoped by role
        IQueryable<StudentAssessment> baseQ = isAdmin
            ? _db.StudentAssessments.Where(sa => sa.IsDeleted != true)
            : _db.StudentAssessments.Where(sa => sa.IsDeleted != true &&
                                                  sa.AssessmentGroup.AdvisorId == user.Id);

        // Accurate counts direct from DB — not limited by Take()
        var totalPending = await baseQ.CountAsync(sa => pendingStatuses.Contains(sa.Status));
        var totalCompleted = await baseQ.CountAsync(sa => completedStatuses.Contains(sa.Status));

        // Top 5 pending for the dashboard list (still capped for performance)
        var pending = await baseQ
            .AsNoTracking()
            .Include(sa => sa.AssessmentGroup)
            .Include(sa => sa.Student)
            .Where(sa => pendingStatuses.Contains(sa.Status))
            .OrderBy(sa => sa.FinalSelfSubmittedAtUtc ?? sa.SubmittedAtUtc)
            .Take(5)
            .ToListAsync();

        // top 5 by default
        var vm = DashboardVm.From(groups, pending, totalPending, totalCompleted, take: 5);
        return View(vm);
    }

    // OPTIONAL: “View all groups” page target for the button
    /* [HttpGet]
      public async Task<IActionResult> Groups()
      {
          var advisorId = _users.GetUserId(User)!;
          var groups = await _groups.ListAdvisorGroupsAsync(advisorId);
          return View(groups.OrderByDescending(g => g.DateAdded ?? DateTime.MinValue).ToList());
      }*/


    [HttpGet]
    public async Task<IActionResult> Groups(int page = 1)
    {
        const int pageSize = 20;
        var user = await _users.GetUserAsync(User);

        var isAdmin = await _users.IsInRoleAsync(user, "Admin");

        var advisorId = _users.GetUserId(User);
        var isAdvisor = await _users.IsInRoleAsync(user, "Advisor");
        //   var isAdmin = User.IsInRole("Admin");
        // var advisorId = _users.GetUserId(User);

        // Base query depends on role
        IQueryable<AssessmentGroup> baseQ = _db.AssessmentGroups.AsNoTracking()
            .Where(g => g.IsDeleted != true && !g.IsArchived);

        if (!isAdmin)
        {
            baseQ = baseQ.Where(g => g.AdvisorId == user.Id);
        }

        // Order newest first and paginate
        var q = baseQ.OrderByDescending(g => g.DateAdded ?? DateTime.MinValue);
        var pageOfGroups = await PaginatedList<AssessmentGroup>.CreateAsync(q, page, pageSize);

        var pageIds = pageOfGroups.Select(g => g.Id).ToList();

        // --- same aggregation code as before, but for pageIds only ---
        var skills = await _db.Skills
            .Where(s => pageIds.Contains(s.AssessmentGroupId) && (s.IsDeleted != true))
            .GroupBy(s => s.AssessmentGroupId)
            .Select(g => new { GroupId = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Cnt);

        var invites = await _db.Invitations
            .Where(i => pageIds.Contains(i.AssessmentGroupId) && (i.IsDeleted != true))
            .GroupBy(i => i.AssessmentGroupId)
            .Select(g => new
            {
                GroupId = g.Key,
                Total = g.Count(),
                Pending = g.Count(i => i.Status == InvitationStatus.Pending && i.ExpiresAtUtc > DateTime.UtcNow)
            })
            .ToListAsync();
        var inviteMapTotal = invites.ToDictionary(x => x.GroupId, x => x.Total);
        var inviteMapPending = invites.ToDictionary(x => x.GroupId, x => x.Pending);

        var assessments = await _db.StudentAssessments
            .Where(sa => pageIds.Contains(sa.AssessmentGroupId) && (sa.IsDeleted != true))
            .GroupBy(sa => sa.AssessmentGroupId)
            .Select(g => new
            {
                GroupId = g.Key,
                Submitted = g.Count(sa =>
                    sa.Status == AssessmentStatus.Submitted
                    || sa.Status == AssessmentStatus.InterimInProgress
                    || sa.Status == AssessmentStatus.InterimCompleted
                    || sa.Status == AssessmentStatus.InterimSentToStudent
                    || sa.Status == AssessmentStatus.FinalSelfAssessmentSubmitted
                    || sa.Status == AssessmentStatus.FinalInProgress),
                Completed = g.Count(sa => sa.Status == AssessmentStatus.Completed
                                       || sa.Status == AssessmentStatus.FinalSentToStudent)
            })
            .ToListAsync();
        var submittedMap = assessments.ToDictionary(x => x.GroupId, x => x.Submitted);
        var completedMap = assessments.ToDictionary(x => x.GroupId, x => x.Completed);

        var groupsStatsQuery = _db.AssessmentGroups
            .Where(g => g.IsDeleted != true);

        var activeGroups = await groupsStatsQuery.CountAsync(g => !g.IsArchived);
        var archivedGroups = await groupsStatsQuery.CountAsync(g => g.IsArchived);

        var vm = new GroupsListVm
        {
            Total = pageOfGroups.TotalItems,
            ActiveGroups = activeGroups,
            ArchivedGroups = archivedGroups,
            Rows = pageOfGroups.Select(g => new GroupsListVm.Row
            {
                Id = g.Id,
                Name = g.Name,
                DateAdded = g.DateAdded,
                IsArchived = g.IsArchived,
                SkillsCount = skills.TryGetValue(g.Id, out var sc) ? sc : 0,
                InvitationsTotal = inviteMapTotal.TryGetValue(g.Id, out var it) ? it : 0,
                InvitationsPending = inviteMapPending.TryGetValue(g.Id, out var ip) ? ip : 0,
                SubmittedCount = submittedMap.TryGetValue(g.Id, out var sub) ? sub : 0,
                CompletedCount = completedMap.TryGetValue(g.Id, out var comp) ? comp : 0,
                HasJoinLink = !string.IsNullOrEmpty(g.GroupJoinToken),
                JoinLinkActive = !string.IsNullOrEmpty(g.GroupJoinToken) && g.JoinLinkEnabled,


            }).ToList(),

            PageIndex = pageOfGroups.PageIndex,
            PageSize = pageOfGroups.PageSize,
            TotalItems = pageOfGroups.TotalItems,
            TotalPages = pageOfGroups.TotalPages
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ArchivedGroups(int page = 1)
    {
        const int pageSize = 20;
        var user = await _users.GetUserAsync(User);

        var isAdmin = await _users.IsInRoleAsync(user, "Admin");

        // Base query for archived groups
        IQueryable<AssessmentGroup> baseQ = _db.AssessmentGroups.AsNoTracking()
            .Where(g => g.IsDeleted != true && g.IsArchived);

        if (!isAdmin)
        {
            baseQ = baseQ.Where(g => g.AdvisorId == user.Id);
        }

        // Order by most recently modified/archived
        var q = baseQ.OrderByDescending(g => g.DateAdded ?? g.DateAdded ?? DateTime.MinValue);
        var pageOfGroups = await PaginatedList<AssessmentGroup>.CreateAsync(q, page, pageSize);

        var pageIds = pageOfGroups.Select(g => g.Id).ToList();

        // Get aggregated data for archived groups
        var skills = await _db.Skills
            .Where(s => pageIds.Contains(s.AssessmentGroupId) && (s.IsDeleted != true))
            .GroupBy(s => s.AssessmentGroupId)
            .Select(g => new { GroupId = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.GroupId, x => x.Cnt);

        var invites = await _db.Invitations
            .Where(i => pageIds.Contains(i.AssessmentGroupId) && (i.IsDeleted != true))
            .GroupBy(i => i.AssessmentGroupId)
            .Select(g => new
            {
                GroupId = g.Key,
                Total = g.Count(),
                Pending = g.Count(i => i.Status == InvitationStatus.Pending && i.ExpiresAtUtc > DateTime.UtcNow)
            })
            .ToListAsync();
        var inviteMapTotal = invites.ToDictionary(x => x.GroupId, x => x.Total);
        var inviteMapPending = invites.ToDictionary(x => x.GroupId, x => x.Pending);

        var assessments = await _db.StudentAssessments
            .Where(sa => pageIds.Contains(sa.AssessmentGroupId) && (sa.IsDeleted != true))
            .GroupBy(sa => sa.AssessmentGroupId)
            .Select(g => new
            {
                GroupId = g.Key,
                Submitted = g.Count(sa =>
                    sa.Status == AssessmentStatus.Submitted
                    || sa.Status == AssessmentStatus.InterimInProgress
                    || sa.Status == AssessmentStatus.InterimCompleted
                    || sa.Status == AssessmentStatus.InterimSentToStudent
                    || sa.Status == AssessmentStatus.FinalSelfAssessmentSubmitted
                    || sa.Status == AssessmentStatus.FinalInProgress),
                Completed = g.Count(sa => sa.Status == AssessmentStatus.Completed
                                       || sa.Status == AssessmentStatus.FinalSentToStudent)
            })
            .ToListAsync();
        var submittedMap = assessments.ToDictionary(x => x.GroupId, x => x.Submitted);
        var completedMap = assessments.ToDictionary(x => x.GroupId, x => x.Completed);

        var vm = new GroupsListVm
        {
            Total = pageOfGroups.TotalItems,
            Rows = pageOfGroups.Select(g => new GroupsListVm.Row
            {
                Id = g.Id,
                Name = g.Name,
                DateAdded = g.DateAdded,
                SkillsCount = skills.TryGetValue(g.Id, out var sc) ? sc : 0,
                InvitationsTotal = inviteMapTotal.TryGetValue(g.Id, out var it) ? it : 0,
                InvitationsPending = inviteMapPending.TryGetValue(g.Id, out var ip) ? ip : 0,
                SubmittedCount = submittedMap.TryGetValue(g.Id, out var sub) ? sub : 0,
                CompletedCount = completedMap.TryGetValue(g.Id, out var comp) ? comp : 0
            }).ToList(),

            PageIndex = pageOfGroups.PageIndex,
            PageSize = pageOfGroups.PageSize,
            TotalItems = pageOfGroups.TotalItems,
            TotalPages = pageOfGroups.TotalPages
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> ArchiveGroup(string groupId)
    {
        try
        {
            await _groups.ArchiveGroupAsync(groupId);
            TempData["SuccessMessage"] = "Group archived successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error archiving group: {ex.Message}";
        }

        return RedirectToAction(nameof(Groups));
    }

    [HttpPost]
    public async Task<IActionResult> UnarchiveGroup(string groupId)
    {
        try
        {
            await _groups.UnarchiveGroupAsync(groupId);
            TempData["SuccessMessage"] = "Group unarchived successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error unarchiving group: {ex.Message}";
        }

        return RedirectToAction(nameof(ArchivedGroups));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteGroup(string groupId)
    {
        try
        {
            var canDelete = await _groups.CanDeleteGroupAsync(groupId);
            if (!canDelete)
            {
                TempData["ErrorMessage"] = "Cannot delete this group because students have already responded to assessments. Please archive it instead.";
                return RedirectToAction(nameof(Groups));
            }

            await _groups.DeleteGroupAsync(groupId);
            TempData["SuccessMessage"] = "Group deleted successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error deleting group: {ex.Message}";
        }

        return RedirectToAction(nameof(Groups));
    }

    // ──────────────────────────────────────────────────────────────
    // Generate (or regenerate) the join link for a group
    // POST /Dashboard/GenerateJoinLink
    // ──────────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateJoinLink(string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId)) return BadRequest();

        var user = await _users.GetUserAsync(User);
        var isAdmin = await _users.IsInRoleAsync(user!, "Admin");

        var group = await _db.AssessmentGroups
            .FirstOrDefaultAsync(g => g.Id == groupId && (g.IsDeleted != true));

        if (group == null) return NotFound();

        // Advisors can only manage their own groups
        if (!isAdmin && group.AdvisorId != user!.Id) return Forbid();

        // Generate a fresh GUID token, enable the link, and set a 30-day expiry
        group.GroupJoinToken = Guid.NewGuid().ToString("N"); // compact 32-char token
        group.JoinLinkEnabled = true;
        group.JoinLinkExpiresAtUtc = DateTime.UtcNow.AddDays(30);

        await _db.SaveChangesAsync();

        // Build the shareable URL and expose it to the teacher
        var joinUrl = Url.Action("JoinGroup", "Invitations",
            new { token = group.GroupJoinToken }, Request.Scheme);

        TempData["JoinLinkUrl"] = joinUrl;
        TempData["JoinLinkGroupId"] = groupId;
        TempData["SuccessMessage"] = "Join link generated. Share it with your students.";

        // Return to whatever page called this — typically the Group detail/confirmation page
        return RedirectToAction(nameof(GroupDetail), new { id = groupId });
    }

    // ──────────────────────────────────────────────────────────────
    // Toggle the join link on/off without destroying the token
    // POST /Dashboard/ToggleJoinLink
    // ──────────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleJoinLink(string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId)) return BadRequest();

        var user = await _users.GetUserAsync(User);
        var isAdmin = await _users.IsInRoleAsync(user!, "Admin");

        var group = await _db.AssessmentGroups
            .FirstOrDefaultAsync(g => g.Id == groupId && (g.IsDeleted != true));

        if (group == null) return NotFound();
        if (!isAdmin && group.AdvisorId != user!.Id) return Forbid();

        // Flip the switch
        group.JoinLinkEnabled = !group.JoinLinkEnabled;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = group.JoinLinkEnabled
            ? "Join link is now active."
            : "Join link has been disabled.";

        return RedirectToAction(nameof(GroupDetail), new { id = groupId });
    }

    [HttpGet]
    public async Task<IActionResult> GroupDetail(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();

        var user = await _users.GetUserAsync(User);
        var isAdmin = await _users.IsInRoleAsync(user!, "Admin");

        var group = await _db.AssessmentGroups
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id && (g.IsDeleted != true));

        if (group == null) return NotFound();
        if (!isAdmin && group.AdvisorId != user!.Id) return Forbid();

        // Stats
        var joinedCount = await _db.StudentAssessments
            .CountAsync(sa => sa.AssessmentGroupId == id && (sa.IsDeleted != true));

        // Build the current join URL (null if no token yet)
        var joinUrl = group.GroupJoinToken != null
            ? Url.Action("JoinGroup", "Invitations",
                new { token = group.GroupJoinToken }, Request.Scheme)
            : null;

        var vm = new GroupDetailVm
        {
            GroupId = group.Id,
            GroupName = group.Name,
            IsArchived = group.IsArchived,
            JoinLinkEnabled = group.JoinLinkEnabled,
            JoinLinkExpiresAtUtc = group.JoinLinkExpiresAtUtc,
            JoinUrl = joinUrl,
            JoinedStudentCount = joinedCount,
            // Pass the TempData url through if we just generated it
            FlashJoinUrl = TempData["JoinLinkUrl"] as string
        };

        return View(vm);
    }

}
