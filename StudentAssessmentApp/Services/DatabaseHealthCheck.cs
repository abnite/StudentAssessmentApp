using Microsoft.Extensions.Diagnostics.HealthChecks;
using StudentAssessmentApp.Data;

namespace StudentAssessmentApp.Services;

// Add this class to your project
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly StudentAssesmentDbContext _dbContext;

    public DatabaseHealthCheck(StudentAssesmentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Try to execute a simple query
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            
            if (canConnect)
            {
                return HealthCheckResult.Healthy("Database connection is healthy");
            }
            
            return HealthCheckResult.Unhealthy("Database connection failed");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection failed", ex);
        }
    }
}