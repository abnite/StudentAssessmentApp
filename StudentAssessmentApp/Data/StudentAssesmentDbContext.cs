using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Data;

public class StudentAssesmentDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    private readonly IHttpContextAccessor accessor;
    public UserManager<ApplicationUser> userManager;

    public StudentAssesmentDbContext(DbContextOptions<StudentAssesmentDbContext> o, IHttpContextAccessor accessor) : base(o)
    {
        this.accessor = accessor;
    }

    public DbSet<AssessmentGroup> AssessmentGroups { get; set; }
    public DbSet<Invitation> Invitations { get; set; }
    public DbSet<AdvisorFeedback> AdvisorFeedbacks { get; set; }
    public DbSet<Skill> Skills { get; set; }
    public DbSet<StudentAssessment> StudentAssessments { get; set; }
    public DbSet<StudentRating> StudentRatings { get; set; }
    public DbSet<UserActivityLog> UserActivityLogs { get; set; }
    public DbSet<StudentProgressNote> StudentProgressNotes { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── AdvisorFeedback: one-to-many from StudentAssessment ───────────────
        // A StudentAssessment has a COLLECTION of AdvisorFeedback records (one per stage).
        // Stage uniqueness is enforced by a filtered unique index in the migration.
        builder.Entity<StudentAssessment>()
            .HasMany(sa => sa.Feedbacks)
            .WithOne(f => f.StudentAssessment)
            .HasForeignKey(f => f.StudentAssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── StudentProgressNote ───────────────────────────────────────────────
        builder.Entity<StudentProgressNote>()
            .HasOne(n => n.StudentAssessment)
            .WithMany(sa => sa.ProgressNotes)
            .HasForeignKey(n => n.StudentAssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StudentProgressNote>()
            .HasOne(n => n.Skill)
            .WithMany()
            .HasForeignKey(n => n.SkillId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);
    }
}
