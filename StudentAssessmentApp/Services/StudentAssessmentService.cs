using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class StudentAssessmentService : IStudentAssessmentService
{
    private readonly StudentAssesmentDbContext _db;
    public StudentAssessmentService(StudentAssesmentDbContext db) => _db = db;

    // ── Shared base query for a student ──────────────────────────────────────
    private IQueryable<StudentAssessment> BaseStudentQuery(string studentId)
        => _db.StudentAssessments
              .AsNoTracking()
              .Where(sa => sa.StudentId == studentId && (sa.IsDeleted != true));

    // ── Shared lightweight include set (for lists) ────────────────────────────
    private IQueryable<StudentAssessment> WithListIncludes(IQueryable<StudentAssessment> q)
        => q.Include(sa => sa.AssessmentGroup).ThenInclude(g => g.Advisor)
            .Include(sa => sa.Ratings)
            .Include(sa => sa.Feedbacks)
            .Include(sa => sa.ProgressNotes);

    // ── Status group helpers ──────────────────────────────────────────────────
    private static readonly AssessmentStatus[] DraftStatuses =
        { AssessmentStatus.Draft };

    private static readonly AssessmentStatus[] UnderReviewStatuses =
    {
        AssessmentStatus.Submitted,
        AssessmentStatus.InterimInProgress,
        AssessmentStatus.InterimCompleted,
        AssessmentStatus.InterimSentToStudent,
        AssessmentStatus.FinalInProgress,
        AssessmentStatus.Completed          // advisor done but not yet released
    };

    private static readonly AssessmentStatus[] CompletedStatuses =
        { AssessmentStatus.FinalSentToStudent };

    // ─────────────────────────────────────────────────────────────────────────
    // Dashboard: counts + previews in one efficient pass
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<StudentDashboardData> GetDashboardDataAsync(string studentId, int previewCount = 3)
    {
        var result = new StudentDashboardData();

        // Three COUNT queries — very fast, no joins needed
        result.DraftCount       = await BaseStudentQuery(studentId).CountAsync(sa => DraftStatuses.Contains(sa.Status));
        result.UnderReviewCount = await BaseStudentQuery(studentId).CountAsync(sa => UnderReviewStatuses.Contains(sa.Status));
        result.CompletedCount   = await BaseStudentQuery(studentId).CountAsync(sa => CompletedStatuses.Contains(sa.Status));

        // Three small preview queries (top N each)
        result.DraftPreview = await WithListIncludes(
            BaseStudentQuery(studentId).Where(sa => DraftStatuses.Contains(sa.Status))
                .OrderByDescending(sa => sa.DateAdded))
            .Take(previewCount).ToListAsync();

        result.UnderReviewPreview = await WithListIncludes(
            BaseStudentQuery(studentId).Where(sa => UnderReviewStatuses.Contains(sa.Status))
                .OrderByDescending(sa => sa.SubmittedAtUtc ?? sa.DateAdded))
            .Take(previewCount).ToListAsync();

        result.CompletedPreview = await WithListIncludes(
            BaseStudentQuery(studentId).Where(sa => CompletedStatuses.Contains(sa.Status))
                .OrderByDescending(sa => sa.FinalSentAtUtc ?? sa.DateAdded))
            .Take(previewCount).ToListAsync();

        // Upcoming meetings — only ones in the future, top 5
        var now = DateTime.UtcNow;
        result.UpcomingMeetings = await WithListIncludes(
            BaseStudentQuery(studentId)
                .Where(sa => sa.ProposedMeetingUtc.HasValue && sa.ProposedMeetingUtc.Value >= now)
                .OrderBy(sa => sa.ProposedMeetingUtc))
            .Take(5).ToListAsync();

        return result;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Paginated full list for My Assessments page
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<(IReadOnlyList<StudentAssessment> Items, int TotalCount)> ListPagedForStudentAsync(
        string studentId, string? statusGroup, int page, int pageSize = 10)
    {
        var q = BaseStudentQuery(studentId);

        q = statusGroup?.ToLowerInvariant() switch
        {
            "draft"       => q.Where(sa => DraftStatuses.Contains(sa.Status)),
            "underreview" => q.Where(sa => UnderReviewStatuses.Contains(sa.Status)),
            "completed"   => q.Where(sa => CompletedStatuses.Contains(sa.Status)),
            _             => q   // "all" — no filter
        };

        q = q.OrderByDescending(sa => sa.SubmittedAtUtc ?? sa.DateAdded);

        var total = await q.CountAsync();
        var items = await WithListIncludes(q)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Full list (used by internal services, not the dashboard)
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<StudentAssessment>> ListForStudentAsync(string studentId)
        => await WithListIncludes(
                BaseStudentQuery(studentId)
                    .OrderByDescending(sa => sa.DateAdded))
            .ToListAsync();

    // ─────────────────────────────────────────────────────────────────────────
    // Existing methods unchanged
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<string> EnsureStudentAssessmentAsync(string studentId, string groupId)
    {
        var groupExists = await _db.AssessmentGroups.AnyAsync(g => g.Id == groupId && (g.IsDeleted != true));
        if (!groupExists) throw new KeyNotFoundException("Group not found.");

        var existing = await _db.StudentAssessments
                                .FirstOrDefaultAsync(sa => sa.StudentId == studentId
                                                        && sa.AssessmentGroupId == groupId
                                                        && (sa.IsDeleted != true));
        if (existing != null) return existing.Id;

        var saNew = new StudentAssessment
        {
            StudentId         = studentId,
            AssessmentGroupId = groupId,
            Status            = AssessmentStatus.Draft
        };
        _db.StudentAssessments.Add(saNew);
        await _db.SaveChangesAsync();
        return saNew.Id;
    }

    public Task<StudentAssessment?> GetAsync(string studentAssessmentId)
        => _db.StudentAssessments
            .AsNoTracking()
            .Include(sa => sa.AssessmentGroup).ThenInclude(g => g.Skills)
            .Include(sa => sa.Ratings)
            .Include(sa => sa.Student)
            .Include(sa => sa.Feedbacks)
            .Include(sa => sa.ProgressNotes).ThenInclude(n => n.Skill)
            .FirstOrDefaultAsync(sa => sa.Id == studentAssessmentId && (sa.IsDeleted != true));

    public async Task UpsertRatingAsync(string studentAssessmentId, string skillId, int current, int target, string? note)
    {
        if (current < 1 || current > 5) throw new ArgumentOutOfRangeException(nameof(current));
        if (target  < 1 || target  > 5) throw new ArgumentOutOfRangeException(nameof(target));

        var sa = await _db.StudentAssessments
                          .FirstOrDefaultAsync(x => x.Id == studentAssessmentId && (x.IsDeleted != true))
                 ?? throw new KeyNotFoundException("Student assessment not found.");

        var skill = await _db.Skills
                             .FirstOrDefaultAsync(s => s.Id == skillId && (s.IsDeleted != true))
                    ?? throw new KeyNotFoundException("Skill not found.");

        if (skill.AssessmentGroupId != sa.AssessmentGroupId)
            throw new InvalidOperationException("Skill does not belong to this assessment group.");

        var rating = await _db.StudentRatings
                              .FirstOrDefaultAsync(r => r.StudentAssessmentId == studentAssessmentId
                                                     && r.SkillId == skillId);
        if (rating == null)
        {
            _db.StudentRatings.Add(new StudentRating
            {
                StudentAssessmentId = studentAssessmentId,
                SkillId             = skillId,
                Current             = current,
                Target              = target,
                StudentNote         = note?.Trim()
            });
        }
        else
        {
            rating.Current     = current;
            rating.Target      = target;
            rating.StudentNote = note?.Trim();
        }

        await _db.SaveChangesAsync();
    }

    public async Task SubmitAsync(string studentAssessmentId)
    {
        var sa = await _db.StudentAssessments
                          .FirstOrDefaultAsync(x => x.Id == studentAssessmentId && (x.IsDeleted != true))
                 ?? throw new KeyNotFoundException("Student assessment not found.");

        sa.Status         = AssessmentStatus.Submitted;
        sa.SubmittedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<StudentAssessment>> ListPendingForAdvisorAsync(string advisorId)
    {
        var pendingStatuses = new[]
        {
            AssessmentStatus.Submitted,
            AssessmentStatus.InterimInProgress,
            AssessmentStatus.InterimCompleted,
            AssessmentStatus.InterimSentToStudent,
            AssessmentStatus.FinalInProgress
        };

        return await _db.StudentAssessments
            .AsNoTracking()
            .Include(sa => sa.Student)
            .Include(sa => sa.AssessmentGroup)
            .Where(sa => (sa.IsDeleted != true)
                      && pendingStatuses.Contains(sa.Status)
                      && sa.AssessmentGroup.AdvisorId == advisorId)
            .OrderByDescending(sa => sa.SubmittedAtUtc ?? sa.DateAdded)
            .ToListAsync();
    }
}
