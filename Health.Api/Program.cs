var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

var healthRecords = new[]
{
    new EnvironmentHealth(1, "Customer A", "AWS", "Healthy", 35, 60),
    new EnvironmentHealth(2, "Customer B", "GCP", "Degraded", 85, 90),
    new EnvironmentHealth(3, "Customer C", "AWS", "Unhealthy", 98, 95),
    new EnvironmentHealth(4, "Customer D", "AZURE", "Healthy", 35, 65)
};

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

app.MapGet("/api/health/{environmentId:int}",
    (int environmentId, ILogger<Program> logger) =>
{
    if (environmentId <= 0)
    {
        return Results.BadRequest(
            "Environment ID must be greater than zero.");
    }

    logger.LogInformation(
        "Checking health for environment {EnvironmentId}",
        environmentId);

    var health = healthRecords.FirstOrDefault(
        h => h.EnvironmentId == environmentId);

    if (health is null)
    {
        logger.LogWarning(
            "Health record not found for environment {EnvironmentId}",
            environmentId);

        return Results.NotFound();
    }

    return Results.Ok(health);
});

app.Run();

record EnvironmentHealth(
    int EnvironmentId,
    string Customer,
    string CloudProvider,
    string Status,
    int CpuUsage,
    int MemoryUsage);