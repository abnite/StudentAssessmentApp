using Microsoft.AspNetCore.Identity;

namespace StudentAssessmentApp.Data;

public class ApplicationUser:IdentityUser
{
    public string? FirstName { get; set; } 
    public string? LastName { get; set; }
    public string? Country { get; set; }
    public Boolean? IsDeleted { get; set; }
    public DateTime? LastLoginTime { get; set; }
}