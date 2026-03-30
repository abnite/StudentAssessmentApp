using System.ComponentModel.DataAnnotations;
using StudentAssesment.CommonEntities;

namespace StudentAssessmentApp.Models;


public class Invitation : EntityHelper
{
    [Required, EmailAddress, MaxLength(190)]
    public string Email { get; set; } = default!;

    [Required]
    public string AssessmentGroupId { get; set; } = default!;
    public AssessmentGroup AssessmentGroup { get; set; } = default!;

    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddDays(14);
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    
    public bool EmailSent { get; set; } = false;
    
    public DateTime DateEmailSentAtUtc { get; set; } = DateTime.UtcNow;
    
    public DateTime? LastResentEmailSentAtUtc { get; set; } = DateTime.UtcNow;

    // If/when the invited email accepts
    public string? AcceptedByUserId { get; set; }
    
    public DateTime? AcceptedAtUtc { get; set; }
}

public enum InvitationStatus { Pending=0, Accepted=1, Expired=2, Revoked=3}
