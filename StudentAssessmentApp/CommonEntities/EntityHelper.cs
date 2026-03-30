using System.ComponentModel.DataAnnotations;
using StudentAssessmentApp.Data;

namespace StudentAssesment.CommonEntities;

public class EntityHelper
{
    [Key]
    public string Id { get; set; }= Guid.NewGuid().ToString();
    public DateTime? DateAdded { get; set; } = DateTime.UtcNow;
    public  ApplicationUser? AddedBy { get; set; }
    public Boolean? IsDeleted { get; set; } = false;
    public DateTime? DateDeleted { get; set; }
    public ApplicationUser? DeletedBy { get; set; }
    public string? Token { get; set; }

    public EntityHelper()
    {
        
        
    }
}