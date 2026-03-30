using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.AspNetCore.Http;

namespace StudentAssessmentApp.Data;

/// <summary>
/// Allows EF Core CLI tools (dotnet ef migrations add / update) to instantiate
/// StudentAssesmentDbContext at design time, without a running web host.
/// The DbContext's constructor needs IHttpContextAccessor, which isn't available
/// at design time — this factory supplies a no-op stub instead.
/// </summary>
public class StudentAssesmentDbContextFactory : IDesignTimeDbContextFactory<StudentAssesmentDbContext>
{
    public StudentAssesmentDbContext CreateDbContext(string[] args)
    {
        // Read connection string from appsettings.json at the project root
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<StudentAssesmentDbContext>();
        optionsBuilder.UseSqlServer(config.GetConnectionString("AssessmentDefault"));

        // Supply a no-op IHttpContextAccessor — not needed for migrations
        var httpContextAccessor = new HttpContextAccessor();

        return new StudentAssesmentDbContext(optionsBuilder.Options, httpContextAccessor);
    }
}
