using Health.Api;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1. Configure HTTP client
// --------------------------------------------------

builder.Services.AddHttpClient("Workloads", client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});

// --------------------------------------------------
// 2. Register monitoring services
// --------------------------------------------------

builder.Services.AddSingleton<WorkloadMonitor>();

builder.Services.AddHostedService<WorkloadMonitoringService>();

// --------------------------------------------------
// 3. Build application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// 4. Health API's own health endpoint
// --------------------------------------------------

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

// --------------------------------------------------
// 5. Retrieve all monitored workloads
// --------------------------------------------------

app.MapGet("/api/health", (WorkloadMonitor monitor) =>
{
    return Results.Ok(monitor.GetAll());
});

// --------------------------------------------------
// 6. Retrieve a specific workload
// --------------------------------------------------

app.MapGet("/api/health/{environmentId:int}",
    (int environmentId, WorkloadMonitor monitor) =>
{
    if (environmentId <= 0)
    {
        return Results.BadRequest(
            "Environment ID must be greater than zero.");
    }

    var result = monitor.GetById(environmentId);

    if (result is null)
    {
        return Results.NotFound(
            $"Environment {environmentId} was not found.");
    }

    return Results.Ok(result);
});

// --------------------------------------------------
// 7. Trigger an immediate health check
// --------------------------------------------------

app.MapPost("/api/health/{environmentId:int}/check",
    async (
        int environmentId,
        WorkloadMonitor monitor,
        CancellationToken cancellationToken) =>
{
    if (environmentId <= 0)
    {
        return Results.BadRequest(
            "Environment ID must be greater than zero.");
    }

    var result = await monitor.CheckByIdAsync(
        environmentId,
        cancellationToken);

    if (result is null)
    {
        return Results.NotFound(
            $"Environment {environmentId} was not found.");
    }

    return Results.Ok(result);
});

// --------------------------------------------------
// 8. Start application
// --------------------------------------------------

app.Run();