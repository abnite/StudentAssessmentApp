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

[Authorize]
public class ReviewsController : Controller
{
    private readonly IStudentAssessmentService _assessSvc;
    private readonly IFeedbackService _feedback;
    private readonly UserManager<ApplicationUser> _users;
    private readonly StudentAssesmentDbContext _db;

    public ReviewsController(IStudentAssessmentService assessSvc, IFeedbackService feedback,
        UserManager<ApplicationUser> users, StudentAssesmentDbContext db)
    { _assessSvc = assessSvc; _feedback = feedback; _users = users; _db = db; }

    private bool CanOpenFinalReview(StudentAssessment sa)
        => sa.FinalSelfSubmittedAtUtc.HasValue
        || sa.Status == AssessmentStatus.FinalInProgress
        || sa.Status == AssessmentStatus.Completed
        || sa.Status == AssessmentStatus.FinalSentToStudent;

    private static bool CanOpenInterimReview(StudentAssessment sa)
        => sa.Status == AssessmentStatus.Submitted
        || sa.Status == AssessmentStatus.InterimInProgress
        || sa.Status == AssessmentStatus.InterimCompleted
        || sa.Status == AssessmentStatus.InterimSentToStudent;

    private async Task<bool> UserCanAccessAssessmentAsync(StudentAssessment sa)
    {
        if (User.IsInRole("Admin"))
            return true;

        var userId = _users.GetUserId(User);
        if (User.IsInRole("Advisor"))
            return sa.AssessmentGroup.AdvisorId == userId;

        if (User.IsInRole("Student"))
            return sa.StudentId == userId;

        return false;
    }

    // ── Final Review (Step 3) ─────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Review(string id)
    {
        var sa = await _assessSvc.GetAsync(id) ?? throw new KeyNotFoundException();
        if (!await UserCanAccessAssessmentAsync(sa) || !User.IsInRole("Advisor") && !User.IsInRole("Admin"))
            return Forbid();

        if (!CanOpenFinalReview(sa))
        {
            TempData["ErrorMessage"] = "The student must submit the final self-assessment before the final advisor review can begin.";
            return RedirectToAction(nameof(AllPending));
        }

        var vm = ReviewVm.From(sa);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ReviewVm vm)
    {
        try
        {
            var advisorId = _users.GetUserId(User)!;

            var advisorScores = vm.AdvisorScores?
                .Where(s => s.Score.HasValue)
                .ToDictionary(s => s.SkillId, s => s.Score!.Value);

            // BUG FIX #4: PerSkillNotes now keyed by SkillId consistently
            await _feedback.SaveFeedbackAsync(
                vm.StudentAssessmentId, advisorId,
                vm.OverallComments, vm.PerSkillNotes, advisorScores);

            // BUG FIX #8: return JSON for AJAX callers so the page can stay put
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true });

            TempData["Saved"] = true;
            return RedirectToAction(nameof(Review), new { id = vm.StudentAssessmentId });
        }
        catch (Exception ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Review), new { id = vm.StudentAssessmentId });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(string id)
    {
        try
        {
            var advisorId = _users.GetUserId(User)!;
            await _feedback.CompleteReviewAsync(id, advisorId);
            // Stay on the review page so advisor can see the Send Final button
            TempData["Completed"] = true;
            return RedirectToAction(nameof(Review), new { id });
        }
        catch (KeyNotFoundException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Review), new { id });
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Unable to complete review. Please try again.";
            return RedirectToAction(nameof(Review), new { id });
        }
    }

    // BUG FIX #5: this action exists but was unreachable — now wired to a button in Review.cshtml
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendFinal(string id)
    {
        var advisorId = _users.GetUserId(User)!;
        try
        {
            await _feedback.SendFinalToStudentAsync(id, advisorId);
            TempData["FinalSent"] = true;
            return RedirectToAction(nameof(Review), new { id });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Review), new { id });
        }
    }

    // ── Interim Review (Steps 2.1 & 2.2) ─────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> InterimReview(string id)
    {
        var sa = await _assessSvc.GetAsync(id) ?? throw new KeyNotFoundException();
        if (!await UserCanAccessAssessmentAsync(sa) || !User.IsInRole("Advisor") && !User.IsInRole("Admin"))
            return Forbid();

        if (!CanOpenInterimReview(sa))
        {
            TempData["ErrorMessage"] = "Interim review is no longer available for this assessment.";
            return RedirectToAction(nameof(AllPending));
        }

        var vm = ReviewVm.From(sa);
        vm.IsInterim = true;
        return View("InterimReview", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInterim(ReviewVm vm)
    {
        try
        {
            var advisorId = _users.GetUserId(User)!;

            var interimScores = vm.InterimAdvisorScores?
                .Where(s => s.Score.HasValue)
                .ToDictionary(s => s.SkillId, s => s.Score!.Value);

            // BUG FIX #2: pass InterimPerSkillNotes, not the shared PerSkillNotes
            await _feedback.SaveInterimFeedbackAsync(
                vm.StudentAssessmentId, advisorId,
                vm.InterimOverallComments, vm.InterimPerSkillNotes, interimScores);

            TempData["Saved"] = true;
            return RedirectToAction(nameof(InterimReview), new { id = vm.StudentAssessmentId });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(InterimReview), new { id = vm.StudentAssessmentId });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendInterim(string id)
    {
        var advisorId = _users.GetUserId(User)!;
        try
        {
            await _feedback.SendInterimToStudentAsync(id, advisorId);
            TempData["InterimSent"] = true;
            return RedirectToAction(nameof(InterimReview), new { id });
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(InterimReview), new { id });
        }
    }

    // ── Student read-only (Steps 2.3 & 5) ────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ReadOnly(string id)
    {
        var sa = await _db.StudentAssessments
            .AsNoTracking()
            .Include(x => x.AssessmentGroup).ThenInclude(g => g.Skills)
            .Include(x => x.Ratings)
            .Include(x => x.Feedbacks)
            .Include(x => x.ProgressNotes).ThenInclude(n => n.Skill)
            .Include(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == id && (x.IsDeleted != true));

        if (sa == null) return NotFound();

        if (!await UserCanAccessAssessmentAsync(sa))
            return Forbid();

        var vm = ReviewVm.From(sa);
        return View("ReadOnly", vm);
    }

    // ── List views ────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ByGroup(string groupId, int page = 1)
    {
        if (string.IsNullOrWhiteSpace(groupId)) return BadRequest();

        var user = await _users.GetUserAsync(User);
        var isAdmin = await _users.IsInRoleAsync(user!, "Admin");

        var groupQuery = _db.AssessmentGroups.AsNoTracking()
            .Where(g => g.Id == groupId && (g.IsDeleted != true));
        if (!isAdmin) groupQuery = groupQuery.Where(g => g.AdvisorId == user!.Id);

        var group = await groupQuery.FirstOrDefaultAsync();
        if (group == null) return NotFound();

        var baseQ = _db.StudentAssessments.AsNoTracking()
            .Include(sa => sa.Student)
            .Include(sa => sa.Feedbacks)
            .Where(sa => sa.AssessmentGroupId == groupId && (sa.IsDeleted != true))
            .OrderByDescending(sa => sa.FinalSelfSubmittedAtUtc ?? sa.SubmittedAtUtc ?? sa.DateAdded ?? DateTime.MinValue);

        var pageList = await PaginatedList<StudentAssessment>.CreateAsync(baseQ, page, 20);

        var vm = new GroupReviewsListVm
        {
            GroupId = group.Id,
            GroupName = group.Name,
            IsCompletedPage = false,
            PageIndex = pageList.PageIndex,
            PageSize = pageList.PageSize,
            TotalItems = pageList.TotalItems,
            TotalPages = pageList.TotalPages,
            Rows = pageList.Select(sa => new GroupReviewsListVm.Row
            {
                AssessmentId = sa.Id,
                StudentName = $"{sa.Student?.FirstName} {sa.Student?.LastName}".Trim(),
                StudentEmail = sa.Student?.Email,
                Status = sa.Status.ToString(),
                SubmittedAtUtc = sa.SubmittedAtUtc,
                CompletedAtUtc = sa.ReviewedAtUtc ?? sa.FinalSentAtUtc,
                HasFeedback = sa.Feedbacks.Any(f => f.Stage == FeedbackStage.Final && f.IsDeleted != true),
                HasInterimResults = sa.Feedbacks.Any(f => f.Stage == FeedbackStage.Interim && f.IsDeleted != true)
            }).ToList()
        };

        return View("ByGroup", vm);
    }

    [HttpGet]
    public async Task<IActionResult> CompletedByGroup(string groupId, int page = 1)
    {
        if (string.IsNullOrWhiteSpace(groupId)) return BadRequest();

        var user = await _users.GetUserAsync(User);
        var isAdmin = await _users.IsInRoleAsync(user!, "Admin");

        var groupQuery = _db.AssessmentGroups.AsNoTracking()
            .Where(g => g.Id == groupId && (g.IsDeleted != true));
        if (!isAdmin) groupQuery = groupQuery.Where(g => g.AdvisorId == user!.Id);

        var group = await groupQuery.FirstOrDefaultAsync();
        if (group == null) return NotFound();

        // BUG FIX #7: include FinalSentToStudent so released assessments appear here
        var completedStatuses = new[] { AssessmentStatus.Completed, AssessmentStatus.FinalSentToStudent };

        var baseQ = _db.StudentAssessments.AsNoTracking()
            .Include(sa => sa.Student)
            .Include(sa => sa.Feedbacks)
            .Where(sa => sa.AssessmentGroupId == groupId
                      && (sa.IsDeleted != true)
                      && completedStatuses.Contains(sa.Status))
            .OrderByDescending(sa => sa.FinalSelfSubmittedAtUtc ?? sa.SubmittedAtUtc ?? sa.DateAdded ?? DateTime.MinValue);

        var pageList = await PaginatedList<StudentAssessment>.CreateAsync(baseQ, page, 20);

        var vm = new GroupReviewsListVm
        {
            GroupId = group.Id,
            GroupName = group.Name,
            IsCompletedPage = true,
            PageIndex = pageList.PageIndex,
            PageSize = pageList.PageSize,
            TotalItems = pageList.TotalItems,
            TotalPages = pageList.TotalPages,
            Rows = pageList.Select(sa => new GroupReviewsListVm.Row
            {
                AssessmentId = sa.Id,
                StudentName = $"{sa.Student?.FirstName} {sa.Student?.LastName}".Trim(),
                StudentEmail = sa.Student?.Email,
                Status = sa.Status.ToString(),
                SubmittedAtUtc = sa.SubmittedAtUtc,
                CompletedAtUtc = sa.ReviewedAtUtc ?? sa.FinalSentAtUtc,
                HasFeedback = sa.Feedbacks.Any(f => f.Stage == FeedbackStage.Final && f.IsDeleted != true),
                HasInterimResults = sa.Feedbacks.Any(f => f.Stage == FeedbackStage.Interim && f.IsDeleted != true)
            }).ToList()
        };

        return View("CompletedByGroup", vm);
    }

    [HttpGet]
    public async Task<IActionResult> AllReviews(int page = 1, int pageSize = 20)
    {
        var baseQ = BaseQueryForAdvisorScope()
            .Where(sa => sa.Status != AssessmentStatus.Draft);

        var pendingStatuses = new[] { AssessmentStatus.Submitted, AssessmentStatus.InterimInProgress,
            AssessmentStatus.InterimCompleted, AssessmentStatus.InterimSentToStudent,
            AssessmentStatus.FinalSelfAssessmentSubmitted, AssessmentStatus.FinalInProgress };
        var completedStatuses = new[] { AssessmentStatus.Completed, AssessmentStatus.FinalSentToStudent };

        var totalAll = await baseQ.CountAsync();
        var totalPending = await baseQ.CountAsync(sa => pendingStatuses.Contains(sa.Status));
        var totalCompleted = await baseQ.CountAsync(sa => completedStatuses.Contains(sa.Status));

        var paged = await PaginatedList<StudentAssessment>.CreateAsync(
            baseQ.OrderByDescending(sa => sa.FinalSelfSubmittedAtUtc ?? sa.SubmittedAtUtc ?? sa.DateAdded).AsNoTracking(), page, pageSize);

        return View("List", BuildListVm("All Reviews", false, paged, totalAll, totalPending, totalCompleted));
    }

    [HttpGet]
    public async Task<IActionResult> AllPending(int page = 1, int pageSize = 20)
    {
        var pendingStatuses = new[]
        {
            AssessmentStatus.Submitted,
            AssessmentStatus.InterimInProgress,
            AssessmentStatus.InterimCompleted,
            AssessmentStatus.InterimSentToStudent,
            AssessmentStatus.FinalSelfAssessmentSubmitted,
            AssessmentStatus.FinalInProgress
        };
        var completedStatuses = new[] { AssessmentStatus.Completed, AssessmentStatus.FinalSentToStudent };

        var baseQ = BaseQueryForAdvisorScope();

        var totalAll = await baseQ.Where(sa => sa.Status != AssessmentStatus.Draft).CountAsync();
        var totalPending = await baseQ.CountAsync(sa => pendingStatuses.Contains(sa.Status));
        var totalCompleted = await baseQ.CountAsync(sa => completedStatuses.Contains(sa.Status));

        var q = baseQ
            .Where(sa => pendingStatuses.Contains(sa.Status))
            .OrderByDescending(sa => sa.FinalSelfSubmittedAtUtc ?? sa.SubmittedAtUtc);

        var paged = await PaginatedList<StudentAssessment>.CreateAsync(q.AsNoTracking(), page, pageSize);
        return View("List", BuildListVm("Pending Reviews", true, paged, totalAll, totalPending, totalCompleted));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private IQueryable<StudentAssessment> BaseQueryForAdvisorScope()
    {
        var baseQ = _db.StudentAssessments
            .Include(sa => sa.AssessmentGroup).ThenInclude(g => g.Advisor)
            .Include(sa => sa.Student)
            .Include(sa => sa.Feedbacks)
            .Where(sa => sa.IsDeleted != true);

        if (User.IsInRole("Advisor"))
        {
            var advisorId = _users.GetUserId(User);
            baseQ = baseQ.Where(sa => sa.AssessmentGroup!.AdvisorId == advisorId);
        }
        return baseQ;
    }

    private static ReviewListVm BuildListVm(string title, bool pendingOnly,
        PaginatedList<StudentAssessment> paged,
        int totalAll = 0, int totalPending = 0, int totalCompleted = 0)
        => new ReviewListVm
        {
            Title = title,
            ShowPendingOnly = pendingOnly,
            TotalAll = totalAll,
            TotalPending = totalPending,
            TotalCompleted = totalCompleted,
            Items = new PaginatedList<ReviewListVm.Item>(
                paged.Select(ToItem).ToList(),
                paged.TotalItems, paged.PageIndex, paged.PageSize)
        };

    private static ReviewListVm.Item ToItem(StudentAssessment sa)
        => new ReviewListVm.Item
        {
            Id = sa.Id,
            GroupId = sa.AssessmentGroupId,
            GroupName = sa.AssessmentGroup?.Name ?? "Assessment",
            StudentName = $"{sa.Student?.FirstName} {sa.Student?.LastName}".Trim(),
            StudentEmail = sa.Student?.Email,
            Status = sa.Status.ToString(),
            SubmittedAtUtc = sa.SubmittedAtUtc,
            ReviewedAtUtc = sa.ReviewedAtUtc,
            HasFeedback = sa.Feedbacks.Any(f => f.Stage == FeedbackStage.Final && f.IsDeleted != true)
        };
}
