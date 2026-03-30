namespace StudentAssessmentApp.ViewModels;

public class GroupsListVm
{
    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();
    
    // NEW: pagination meta
    public int PageIndex { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    
    public int ActiveGroups { get; set; }
    public int ArchivedGroups { get; set; }

    public class Row
    {
        public string Id { get; set; } = default!;
        public string Name { get; set; } = default!;
        public DateTime? DateAdded { get; set; }

        public int SkillsCount { get; set; }
        public int InvitationsTotal { get; set; }
        public int InvitationsPending { get; set; }

        public int SubmittedCount { get; set; }
        public int CompletedCount { get; set; }
        public bool IsArchived { get; set; }
        public bool AnyInvitations => InvitationsTotal > 0;
        public bool HasJoinLink    { get; set; }
        public bool JoinLinkActive { get; set; }
    }
}