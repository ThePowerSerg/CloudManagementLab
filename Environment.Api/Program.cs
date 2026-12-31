var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("HealthApi", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["HealthApiUrl"]
        ?? "http://localhost:5002");

    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

var environments = new[]
{
    new CloudEnvironment(1, "Customer A", "AWS", "Production"),
    new CloudEnvironment(2, "Customer B", "GCP", "Development"),
    new CloudEnvironment(3, "Customer C", "AWS", "Testing")
};

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

app.MapGet("/api/environments", () => environments);

app.MapGet("/api/environments/{id:int}",
    async Task<IResult> (
        int id,
        IHttpClientFactory httpClientFactory,
        ILogger<Program> logger) =>
{
    var environment = environments
        .FirstOrDefault(e => e.Id == id);

    if (environment is null)
        return Results.NotFound();

    logger.LogInformation(
        "Retrieving environment {EnvironmentId}", id);

    try
    {
        var client = httpClientFactory.CreateClient("HealthApi");

        var health = await client
            .GetFromJsonAsync<EnvironmentHealth>(
                $"/api/health/{id}");

        return Results.Ok(new
        {
            environment,
            health
        });
    }
    catch (Exception ex) when (
        ex is HttpRequestException or TaskCanceledException)
    {
        logger.LogError(ex,
            "Health API unavailable for environment {EnvironmentId}",
            id);

        return Results.Problem(
            title: "Health API unavailable",
            statusCode: 503);
    }
});

app.Run();

record CloudEnvironment(
    int Id,
    string Customer,
    string CloudProvider,
    string Type);

record EnvironmentHealth(
    int EnvironmentId,
    string Status,
    int CpuUsage,
    int MemoryUsage);