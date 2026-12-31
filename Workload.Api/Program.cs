using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Identify the customer environment associated
// with this particular application instance.
var environmentId =
    builder.Configuration.GetValue<int>("EnvironmentId", 1);

var customer =
    builder.Configuration["Customer"] ?? "Customer A";

var cloudProvider =
    builder.Configuration["CloudProvider"] ?? "AWS";

// Maintain the current operational state in memory.
builder.Services.AddSingleton<WorkloadState>();

// Register ASP.NET Core health checks.
builder.Services.AddHealthChecks()
    .AddCheck<WorkloadHealthCheck>(
        "workload",
        tags: new[] { "ready" });

var app = builder.Build();

// Verify that the application process is responding.
app.MapHealthChecks("/health/live",
    new HealthCheckOptions
    {
        Predicate = _ => false
    });

// Verify that the workload is operational.
app.MapHealthChecks("/health/ready",
    new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

// Return information about this workload.
app.MapGet("/api/workload",
    (WorkloadState state) =>
{
    return Results.Ok(new
    {
        environmentId,
        customer,
        cloudProvider,
        status = state.IsHealthy
            ? "Healthy"
            : "Unhealthy",
        delayMs = state.DelayMs
    });
});

// Restore normal operations.
app.MapPost("/api/simulation/healthy",
    (WorkloadState state, ILogger<Program> logger) =>
{
    state.IsHealthy = true;
    state.DelayMs = 0;

    logger.LogInformation(
        "Environment {EnvironmentId} restored",
        environmentId);

    return Results.Ok(state);
});

// Simulate an operational failure.
app.MapPost("/api/simulation/unhealthy",
    (WorkloadState state, ILogger<Program> logger) =>
{
    state.IsHealthy = false;
    state.DelayMs = 0;

    logger.LogWarning(
        "Environment {EnvironmentId} is unhealthy",
        environmentId);

    return Results.Ok(state);
});

// Simulate slow health check responses.
app.MapPost("/api/simulation/slow",
    (WorkloadState state, ILogger<Program> logger) =>
{
    state.IsHealthy = true;
    state.DelayMs = 3000;

    logger.LogWarning(
        "Environment {EnvironmentId} experiencing latency",
        environmentId);

    return Results.Ok(state);
});

// Retrieve the current simulation state.
app.MapGet("/api/simulation",
    (WorkloadState state) => Results.Ok(state));

app.Run();
