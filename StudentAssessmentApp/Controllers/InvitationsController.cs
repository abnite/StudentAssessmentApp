// ============================================================
// FILE: Controllers/InvitationsController.cs  (FULL REPLACEMENT)
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Controllers;

public class InvitationsController : Controller
{
    private readonly StudentAssesmentDbContext _db;
    private readonly IStudentAssessmentService _assessments;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public InvitationsController(
        StudentAssesmentDbContext db,
        IStudentAssessmentService assessments,
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn)
    {
        _db = db; _assessments = assessments; _users = users; _signIn = signIn;
    }

    // ──────────────────────────────────────────────────────────────
    // EXISTING: Accept an individual email invitation
    // GET /Invitations/Accept?token=<per-invitation-token>
    // ──────────────────────────────────────────────────────────────
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Accept(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return BadRequest("Missing token.");

        var now = DateTime.UtcNow;
        var inv = await _db.Invitations
            .Include(i => i.AssessmentGroup)
            .FirstOrDefaultAsync(i =>
                i.Token == token &&
                (i.IsDeleted != true) &&
                i.Status == InvitationStatus.Pending &&
                i.ExpiresAtUtc > now);

        if (inv == null) return Unauthorized("This invitation is invalid or has expired.");

       // var returnUrl = Url.Action(nameof(Accept), "Invitations", new { token }, Request.Scheme);
        
        var returnUrl = Url.Action(nameof(Accept), "Invitations", new { token });

        // Does an account exist for the invited email?
        var invitedUser = await _users.FindByEmailAsync(inv.Email);

        // 1) Not authenticated yet
        if (!(User?.Identity?.IsAuthenticated ?? false))
        {
            if (invitedUser == null)
                return RedirectToAction("Register", "Account", new { email = inv.Email, returnUrl });

            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        // 2) Authenticated — ensure the signed-in user matches the invite
        var currentUser = await _users.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        if (!string.Equals(currentUser.Email, inv.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (invitedUser == null)
            {
                await _signIn.SignOutAsync();
                return RedirectToAction("Register", "Account", new { email = inv.Email, returnUrl });
            }

            await _signIn.SignOutAsync();
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        // Provision student
        await ProvisionStudentAsync(currentUser, inv.AssessmentGroupId);

        // Mark invitation accepted
        inv.Status = InvitationStatus.Accepted;
        inv.AcceptedByUserId = currentUser.Id;
        inv.AcceptedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return RedirectToAction("Assess", "StudentAssessments", new { groupId = inv.AssessmentGroupId });
    }

    // ──────────────────────────────────────────────────────────────
    // NEW: Join a group via a shareable link (no per-student email required)
    // GET /Invitations/JoinGroup?token=<GroupJoinToken>
    // ──────────────────────────────────────────────────────────────
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> JoinGroup(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return BadRequest("Missing join token.");

        // Validate the group's join link
        var now = DateTime.UtcNow;
        var group = await _db.AssessmentGroups
            .FirstOrDefaultAsync(g =>
                g.GroupJoinToken == token &&
                g.JoinLinkEnabled &&
                (g.IsDeleted != true) &&
                (g.JoinLinkExpiresAtUtc == null || g.JoinLinkExpiresAtUtc > now));

        if (group == null)
        {
            // Render a friendly "link unavailable" view rather than a raw 401
            return View("JoinLinkUnavailable");
        }

        // Build the returnUrl so post-login/register flow lands back here
       // var returnUrl = Url.Action(nameof(JoinGroup), "Invitations", new { token }, Request.Scheme);
       
       var returnUrl = Url.Action(nameof(JoinGroup), "Invitations", new { token });
  
        // Not authenticated — send to Register (preferred for new students)
        if (!(User?.Identity?.IsAuthenticated ?? false))
            return RedirectToAction("Register", "Account", new { returnUrl });

        // Authenticated — provision immediately
        var currentUser = await _users.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        await ProvisionStudentAsync(currentUser, group.Id);

        // Friendly redirect straight into the assessment
        return RedirectToAction("Assess", "StudentAssessments", new { groupId = group.Id });
    }

    // ──────────────────────────────────────────────────────────────
    // Shared helper: assign Student role + create StudentAssessment row
    // ──────────────────────────────────────────────────────────────
    private async Task ProvisionStudentAsync(ApplicationUser user, string groupId)
    {
        if (!await _users.IsInRoleAsync(user, "Student"))
            await _users.AddToRoleAsync(user, "Student");

        await _assessments.EnsureStudentAssessmentAsync(user.Id, groupId);
    }
}
