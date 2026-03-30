using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Controllers;

public class InvitationsController1 : Controller
{
    // GET
    private readonly StudentAssesmentDbContext _db;
    private readonly IStudentAssessmentService _assessments;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public InvitationsController1(
        StudentAssesmentDbContext db,
        IStudentAssessmentService assessments,
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn)
    {
        _db = db; _assessments = assessments; _users = users; _signIn = signIn;
    }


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

        var returnUrl = Url.Action(nameof(Accept), "Invitations", new { token }, Request.Scheme);

        // Does an account exist for the invited email?
        var invitedUser = await _users.FindByEmailAsync(inv.Email);

        // 1) Not authenticated yet
        if (!(User?.Identity?.IsAuthenticated ?? false))
        {
            if (invitedUser == null)
            {
                // No account -> send to Register with email prefilled and returnUrl back to Accept
                return RedirectToAction("Register", "Account", new { email = inv.Email, returnUrl });
            }

            // Account exists -> send to Login
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        // 2) Authenticated, but ensure the signed-in user matches the invite
        var currentUser = await _users.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        if (!string.Equals(currentUser.Email, inv.Email, StringComparison.OrdinalIgnoreCase))
        {
            // Logged in as different user.
            // If the invited address has no account, push them to Register with that email.
            if (invitedUser == null)
            {
                await _signIn.SignOutAsync();
                return RedirectToAction("Register", "Account", new { email = inv.Email, returnUrl });
            }

            // If the invited address does have an account, ask them to log in as that account.
            await _signIn.SignOutAsync();
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        // Ensure Student role
        if (!await _users.IsInRoleAsync(currentUser, "Student"))
            await _users.AddToRoleAsync(currentUser, "Student");

        // Ensure a StudentAssessment exists for this group
        var studentAssessmentId =
            await _assessments.EnsureStudentAssessmentAsync(currentUser.Id, inv.AssessmentGroupId);

        // Mark invitation accepted
        inv.Status = InvitationStatus.Accepted;
        inv.AcceptedByUserId = currentUser.Id;
        inv.AcceptedAtUtc = DateTime.UtcNow; // add column if you want audit
        await _db.SaveChangesAsync();

        // Go to the self-assessment form
        return RedirectToAction("Assess", "StudentAssessments", new { groupId = inv.AssessmentGroupId });
    }


    /*  // GET /Invitations/Accept?token=abcd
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

          // Require login; after login, return to this Accept route to finish
          if (!User.Identity?.IsAuthenticated ?? true)
          {
              var returnUrl = Url.Action(nameof(Accept), "Invitations", new { token }, Request.Scheme);
              return RedirectToAction("Login", "Account", new { returnUrl });
          }

          // Ensure logged-in user email matches invite (simple guard)
          var user = await _users.GetUserAsync(User);
          if (user == null) return Unauthorized();
          if (!string.Equals(user.Email, inv.Email, StringComparison.OrdinalIgnoreCase))
              return Forbid("This invite was sent to a different email address.");

          // Ensure role Student
          if (!await _users.IsInRoleAsync(user, "Student"))
              await _users.AddToRoleAsync(user, "Student");

          // Ensure a StudentAssessment exists for this group
          var studentAssessmentId = await _assessments.EnsureStudentAssessmentAsync(user.Id, inv.AssessmentGroupId);

          // Mark invitation accepted
          inv.Status = InvitationStatus.Accepted;
          inv.AcceptedByUserId = user.Id;
          inv.AcceptedAtUtc = DateTime.UtcNow;
          await _db.SaveChangesAsync();

          // Go to the self-assessment form
          return RedirectToAction("Assess", "StudentAssessments", new { groupId = inv.AssessmentGroupId });
      }*/
}