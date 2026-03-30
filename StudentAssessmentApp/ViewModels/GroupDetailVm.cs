namespace StudentAssessmentApp.ViewModels;

public class GroupDetailVm
{
    public string GroupId              { get; set; } = string.Empty;
    public string GroupName            { get; set; } = string.Empty;
    public bool   IsArchived           { get; set; }
    public bool      JoinLinkEnabled      { get; set; }
    public DateTime? JoinLinkExpiresAtUtc { get; set; }
    public string? JoinUrl  { get; set; }

    public string? FlashJoinUrl { get; set; }
    public int JoinedStudentCount { get; set; }
    public bool HasJoinLink => !string.IsNullOrEmpty(JoinUrl);

    public bool IsExpired => JoinLinkExpiresAtUtc.HasValue && JoinLinkExpiresAtUtc.Value < DateTime.UtcNow;
    public string LinkStatusBadge => !HasJoinLink ? "Not Created"
        : IsExpired ? "Expired" : JoinLinkEnabled ? "Active" : "Disabled";

    public string LinkStatusCssClass => !HasJoinLink ? "badge-secondary"
        : IsExpired ? "badge-danger"
        : JoinLinkEnabled ? "badge-success"
        : "badge-warning"; 
}