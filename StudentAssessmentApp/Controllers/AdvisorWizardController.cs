using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;
using StudentAssessmentApp.ViewModels;

namespace StudentAssessmentApp.Controllers;

[Authorize(Roles="Advisor,Admin")]
public class AdvisorWizardController : Controller
{
    private readonly IAssessmentGroupService _groups;
    private readonly ISkillService _skills;
    private readonly IInvitationService _invites;
    private readonly UserManager<ApplicationUser> _users;
    
    private readonly StudentAssesmentDbContext _db;

    public AdvisorWizardController(
        IAssessmentGroupService groups, ISkillService skills,
        IInvitationService invites, UserManager<ApplicationUser> users, StudentAssesmentDbContext db)
    {
        _groups = groups; _skills = skills; _invites = invites; _users = users;
        _db = db;
    }

    // STEP 1: Group details (Name, etc.)
    [HttpGet]
    public IActionResult Step1() => View(new GroupCreateVm());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Step1(GroupCreateVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var advisorId = _users.GetUserId(User)!;
        var groupId = await _groups.CreateGroupAsync(advisorId, vm.Name, vm.Description, vm.TargetMonths);
        TempData["GroupId"] = groupId;
        return RedirectToAction(nameof(Step2_Skills), new { id = groupId });
    }

    // STEP 2: Add/Order skills + importance
    [HttpGet]
    public async Task<IActionResult> Step2_Skills(string id)
    {
        /*var g = await _groups.GetAsync(id) ?? throw new KeyNotFoundException();
        return View(new SkillUpsertVm { GroupId = id, Existing = g.Skills.ToList() });*/
        var g = await _groups.GetAsync(id) ?? throw new KeyNotFoundException();
        ViewBag.GroupName = g.Name; // or from user subscription
        ViewBag.RemainingSkills = 15 - g.Skills.Count; // or plan-specific cap
        return View(new SkillUpsertVm { GroupId = id, Existing = g.Skills.OrderBy(s=>s.DisplayOrder).ToList() });

    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Step2_Skills(SkillUpsertVm vm)
    {
        if (vm.NewOrEditedSkills == null || vm.NewOrEditedSkills.Count == 0)
            return RedirectToAction(nameof(Step2_Skills), new { id = vm.GroupId });

        var row = vm.NewOrEditedSkills[0];
        if (!string.IsNullOrWhiteSpace(row?.Name))
        {
            // display order: append to end
            var existing = await _skills.ListByGroupAsync(vm.GroupId);
            var nextOrder = existing.Count;
            await _skills.AddOrUpdateSkillAsync(vm.GroupId, row.Id, row.Name.Trim(), row.Importance, nextOrder);
        }
        // reload page so it shows in "Added Skills"
        return RedirectToAction(nameof(Step2_Skills), new { id = vm.GroupId });
    }
    
    [HttpGet]
    public async Task<IActionResult> EditSkill(string groupId, string skillId)
    {
        var g = await _groups.GetAsync(groupId) ?? throw new KeyNotFoundException();
        var s = g.Skills.FirstOrDefault(x=>x.Id == skillId) ?? throw new KeyNotFoundException();
        var vm = new SkillUpsertVm {
            GroupId = groupId,
            Existing = g.Skills.OrderBy(x=>x.DisplayOrder).ToList(),
            NewOrEditedSkills = new List<SkillUpsertVm.SkillRow> 
            {
                new SkillUpsertVm.SkillRow(s.Id, s.Name, s.Importance)
            }
        };
        ViewBag.GroupName = g.Name; 
        ViewBag.RemainingSkills = 15-g.Skills.Count; 
        ViewBag.PlanType=""; // as needed
        return View("Step2_Skills", vm);
    }

    [HttpGet]
    public async Task<IActionResult> DeleteSkill(string groupId, string skillId)
    {
        await _skills.RemoveSkillAsync(groupId, skillId);
        return RedirectToAction(nameof(Step2_Skills), new { id = groupId });
    }


    // STEP 3: Review skills
    [HttpGet]
    public async Task<IActionResult> Step3_Review(string id)
    {
        var g = await _groups.GetAsync(id) ?? throw new KeyNotFoundException();
        ViewBag.GroupName = g.Name;
        ViewBag.PlanType = "Free"; // or from subscription
        ViewBag.RemainingSkills = 15 - g.Skills.Count; // adjust per plan

        var vm = new SkillReviewVm { GroupId = id, Skills = g.Skills.OrderBy(s=>s.DisplayOrder).ToList() };
        return View(vm);
    }


    // STEP 4A: Import CSV
    [HttpGet]
    public IActionResult Step4_Import(string id) => View(new InviteUploadVm { GroupId = id });
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Step4_Import(InviteUploadVm vm)
    {
        if (vm.Csv == null || vm.Csv.Length == 0)
        {
            ModelState.AddModelError("", "Please upload a CSV file with emails.");
            return View(vm);
        }
        using var s = vm.Csv.OpenReadStream();
        await _invites.ImportCsvAsync(vm.GroupId, s, vm.DefaultMessage);
        return RedirectToAction(nameof(Step4_AddRecipients), new { id = vm.GroupId });
    }

    // STEP 4B: Manually add recipients
    [HttpGet]
    public async Task<IActionResult> Step4_AddRecipients(string id)
    {
        var invites = await _invites.ListAsync(id);
        return View(new InviteComposeVm { GroupId = id, Recipients = invites.Select(i => i.Email).ToList() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRecipient(InviteComposeVm vm)
    { 
        if (!string.IsNullOrWhiteSpace(vm.NewEmail))
            await _invites.AddRecipientAsync(vm.GroupId, vm.NewEmail);
      
        return RedirectToAction(nameof(Step4_AddRecipients), new { id = vm.GroupId });
    }

    // STEP 5: Send message
  //  [HttpGet]
  //  public IActionResult Step5_Send(string id) => View(new InviteComposeVm { GroupId = id });
  [HttpGet]
  public async Task<IActionResult> Step5_Send(string id)
  {
      // pull only PENDING (not deleted, not expired) invites
      var pending = await _invites.ListAsync(id, InvitationStatus.Pending);

      var vm = new InviteComposeVm
      {
          GroupId = id,
          Recipients = pending.Select(i => i.Email).ToList(),
      };

      return View(vm);
  }

    
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Step5_Send(InviteComposeVm vm)
    {
        var user = await _users.GetUserAsync(User);
        var count = await _invites.SendAsync(vm.GroupId, user!.FirstName ?? user.Email!, user.Email!, vm.Message);
        
        TempData["SentCount"] = count;
        return RedirectToAction(nameof(Step5_SentConfirmation), new { id = vm.GroupId });
    }

    [HttpGet]
    public IActionResult Step5_SentConfirmation(string id)
    {
       // View(model: id);
       var getGroupName= _db.AssessmentGroups.Where(i=>i.Id==id).FirstOrDefault();

       ViewBag.GroupName = getGroupName.Name;
       ViewBag.GroupId = id;
       return View();
    }
    
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DownloadInviteTemplate()
    {
        var csv = "Email,FirstName,LastName,Message\r\n" +
                  "jane.doe@school.edu,Jane,Doe,Looking forward to your assessment.\r\n" +
                  "john.smith@school.edu,John,Smith,\r\n";

        var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
        return File(bytes, "text/csv", "invite-template.csv");
    }
    
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRecipient(string groupId, string email)
    {
        if (string.IsNullOrWhiteSpace(groupId) || string.IsNullOrWhiteSpace(email))
            return BadRequest();

        // Find the invite
        var invite = await _db.Invitations
            .FirstOrDefaultAsync(i => i.AssessmentGroupId == groupId &&
                                      i.Email == email &&
                                      i.IsDeleted != true);

        if (invite != null)
        {
            invite.IsDeleted = true;
            invite.DateDeleted = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Step4_AddRecipients), new { id = groupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearRecipients(string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId))
            return BadRequest();

        var invites = await _db.Invitations
            .Where(i => i.AssessmentGroupId == groupId && i.IsDeleted != true)
            .ToListAsync();

        foreach (var inv in invites)
        {
            inv.IsDeleted = true;
            inv.DateDeleted = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Step4_AddRecipients), new { id = groupId });
    }


}
