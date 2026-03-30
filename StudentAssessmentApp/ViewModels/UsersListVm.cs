using System.Collections.Generic;
using StudentAssessmentApp.ApplicationClass; // for PaginatedList<T>

namespace StudentAssessmentApp.ViewModels
{
    public class UsersListVm
    {
        public string? Query { get; set; }
        public PaginatedList<UserRow> Page { get; set; } = default!;
        public int? PageSize { get; set; }

        public class UserRow
        {
            public string Id { get; set; } = default!;
            public string Email { get; set; } = "";
            public string Name { get; set; } = "";
            public string PhoneNo { get; set; } = "N/A";
            public string Country { get; set; } = "N/A";
            public string Status { get; set; } = "Not Confirmed";
            public List<string> Roles { get; set; } = new();
            public string LastLogin { get; set; } = "N/A";
        }
    }
}