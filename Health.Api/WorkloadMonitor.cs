using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Health.Api;

public class WorkloadMonitor(
    IHttpClientFactory httpClientFactory,
    ILogger<WorkloadMonitor> logger)
{
    private readonly ConcurrentDictionary<int, WorkloadHealthResult>
        _results = new();

    private readonly List<WorkloadTarget> _targets =
    [
        new(1, "Customer A", "AWS",
            "http://localhost:5003"),

        new(2, "Customer B", "GCP",
            "http://localhost:5004"),

        new(3, "Customer C", "AWS",
            "http://localhost:5005"),

        new(4, "Customer D", "Azure",
            "http://localhost:5006")
    ];

    public IEnumerable<WorkloadHealthResult> GetAll()
    {
        return _targets.Select(target =>
            _results.TryGetValue(target.EnvironmentId, out var result)
                ? result
                : CreateInitialResult(target));
    }

    public WorkloadHealthResult? GetById(int environmentId)
    {
        var target = _targets.FirstOrDefault(
            t => t.EnvironmentId == environmentId);

        if (target is null)
            return null;

        return _results.TryGetValue(environmentId, out var result)
            ? result
            : CreateInitialResult(target);
    }

    public async Task CheckAllAsync(
        CancellationToken cancellationToken = default)
    {
        foreach (var target in _targets)
        {
            await CheckWorkloadAsync(target, cancellationToken);
        }
    }

    public async Task<WorkloadHealthResult> CheckWorkloadAsync(
        WorkloadTarget target,
        CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("Workloads");

        var stopwatch = Stopwatch.StartNew();

        try
        {
            logger.LogInformation(
                "Checking workload {EnvironmentId} at {Url}",
                target.EnvironmentId,
                target.Url);

            using var response = await client.GetAsync(
                $"{target.Url}/health/ready",
                cancellationToken);

            stopwatch.Stop();

            var status = DetermineStatus(
                response.StatusCode,
                stopwatch.Elapsed.TotalMilliseconds);

            var result = new WorkloadHealthResult(
                target.EnvironmentId,
                target.Customer,
                target.CloudProvider,
                status,
                stopwatch.Elapsed.TotalMilliseconds,
                (int)response.StatusCode,
                DateTime.UtcNow,
                null);

            _results[target.EnvironmentId] = result;

            logger.LogInformation(
                "Workload {EnvironmentId}: {Status}, {ResponseTime} ms",
                target.EnvironmentId,
                status,
                result.ResponseTimeMs);

            return result;
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            return SaveUnreachable(
                target,
                stopwatch.Elapsed.TotalMilliseconds,
                "Health check timed out.");
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();

            return SaveUnreachable(
                target,
                stopwatch.Elapsed.TotalMilliseconds,
                ex.Message);
        }
    }

    private static string DetermineStatus(
        HttpStatusCode httpStatusCode,
        double responseTimeMs)
    {
        if (httpStatusCode == HttpStatusCode.ServiceUnavailable)
            return "Unhealthy";

        if (!((int)httpStatusCode >= 200 &&
              (int)httpStatusCode < 300))
            return "Unhealthy";

        if (responseTimeMs > 2000)
            return "Unhealthy";

        if (responseTimeMs >= 500)
            return "Degraded";

        return "Healthy";
    }

    private WorkloadHealthResult SaveUnreachable(
        WorkloadTarget target,
        double responseTimeMs,
        string error)
    {
        logger.LogWarning(
            "Workload {EnvironmentId} unreachable: {Error}",
            target.EnvironmentId,
            error);

        var result = new WorkloadHealthResult(
            target.EnvironmentId,
            target.Customer,
            target.CloudProvider,
            "Unreachable",
            responseTimeMs,
            null,
            DateTime.UtcNow,
            error);

        _results[target.EnvironmentId] = result;

        return result;
    }

    private static WorkloadHealthResult CreateInitialResult(
        WorkloadTarget target)
    {
        return new WorkloadHealthResult(
            target.EnvironmentId,
            target.Customer,
            target.CloudProvider,
            "Unknown",
            null,
            null,
            DateTime.MinValue,
            "Initial health check has not completed.");
    }
    public async Task<WorkloadHealthResult?> CheckByIdAsync(
        int environmentId,
        CancellationToken cancellationToken = default)
    {
        var target = _targets.FirstOrDefault(
            t => t.EnvironmentId == environmentId);

        if (target is null)
            return null;

        return await CheckWorkloadAsync(target, cancellationToken);
    }
}