using Microsoft.Extensions.Diagnostics.HealthChecks;

public class WorkloadHealthCheck(
    WorkloadState state,
    ILogger<WorkloadHealthCheck> logger)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        // Simulate a slow operational dependency.
        if (state.DelayMs > 0)
        {
            await Task.Delay(
                state.DelayMs,
                cancellationToken);
        }

        if (!state.IsHealthy)
        {
            logger.LogWarning(
                "Workload health check failed");

            return HealthCheckResult.Unhealthy(
                "Workload is experiencing an operational failure");
        }

        return HealthCheckResult.Healthy(
            "Workload is operational");
    }
}