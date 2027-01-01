namespace Health.Api;

public class WorkloadMonitoringService(
    WorkloadMonitor monitor,
    ILogger<WorkloadMonitoringService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Workload monitoring service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await monitor.CheckAllAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Unexpected error during workload monitoring.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(15),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
