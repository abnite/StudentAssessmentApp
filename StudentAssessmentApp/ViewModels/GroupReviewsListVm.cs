namespace StudentAssessmentApp.ViewModels;

public class GroupReviewsListVm
{
    public string GroupId { get; set; } = default!;
    public string GroupName { get; set; } = "";
    public bool IsCompletedPage { get; set; }

    // Paging
    public int PageIndex { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }

    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public string AssessmentId { get; set; } = default!;
        public string? StudentName { get; set; }
        public string? StudentEmail { get; set; }
        public string Status { get; set; } = "";
        public DateTime? SubmittedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public bool HasFeedback { get; set; }
        public bool HasInterimResults { get; set; }
    }
}