var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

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
    logger.LogInformation(
        "Checking health for environment {EnvironmentId}",
        environmentId);

    return Results.Ok(new
    {
        environmentId,
        status = "Healthy",
        cpuUsage = 35,
        memoryUsage = 60
    });
});

app.Run();
