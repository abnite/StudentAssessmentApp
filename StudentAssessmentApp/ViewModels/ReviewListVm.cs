using StudentAssessmentApp.ApplicationClass;

namespace StudentAssessmentApp.ViewModels;

public class ReviewListVm
{

    public string? Title { get; set; }
    public PaginatedList<Item> Items { get; set; } = default!;

    public bool ShowPendingOnly { get; set; }

    // Accurate totals from DB — not limited to the current page
    public int TotalAll { get; set; }
    public int TotalPending { get; set; }
    public int TotalCompleted { get; set; }

    public class Item
    {
        public string Id { get; set; } = default!;
        public string GroupId { get; set; } = default!;
        public string GroupName { get; set; } = "";
        public string StudentName { get; set; } = "";

        public string? StudentEmail { get; set; }
        public string Status { get; set; } = "";
        public DateTime? SubmittedAtUtc { get; set; }

        public DateTime? ReviewedAtUtc { get; set; }

        public bool HasFeedback { get; set; }
    }
}