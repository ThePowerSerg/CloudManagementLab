// Load configuration and set up the default ASP.NET Core services.
var builder = WebApplication.CreateBuilder(args);

// Configure the named Health API client with a local fallback URL and a five-second timeout.
builder.Services.AddHttpClient("HealthApi", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["HealthApiUrl"]
        ?? "http://localhost:5002");

    client.Timeout = TimeSpan.FromSeconds(5);
});

// Build the application so its routes can be registered.
var app = builder.Build();

// Keep the sample environments in memory for both environment routes.
var environments = new[]
{
    new CloudEnvironment(1, "Customer A", "AWS", "Production"),
    new CloudEnvironment(2, "Customer B", "GCP", "Development"),
    new CloudEnvironment(3, "Customer C", "AWS", "Testing"),
    new CloudEnvironment(4, "Customer D", "AZURE", "Staging")
};

// Report that this API is running without checking any dependencies.
app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

// List all environments without requesting their health data.
app.MapGet("/api/environments", () => environments);

// Return one environment together with its health data.
app.MapGet("/api/environments/{id:int}",
    async Task<IResult> (
        int id,
        IHttpClientFactory httpClientFactory,
        ILogger<Program> logger) =>
{
    // Return 404 for an unknown ID before calling the Health API.
    var environment = environments
        .FirstOrDefault(e => e.Id == id);

    if (environment is null)
        return Results.NotFound();

    // Include the environment ID in the log so requests can be traced by environment.
    logger.LogInformation(
        "Retrieving environment {EnvironmentId}", id);

    try
    {
        // Use the configured client to fetch and deserialize the health response.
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
    // Log request failures and cancellations and return HTTP 503 to the caller.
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

// Start the server and listen for requests until shutdown.
app.Run();

// Define the environment details returned by the list and detail routes.
record CloudEnvironment(
    int Id,
    string Customer,
    string CloudProvider,
    string Type);

// Match the JSON fields returned by the Health API.
record EnvironmentHealth(
    int EnvironmentId,
    string Customer,
    string CloudProvider,
    string Status,
    double? ResponseTimeMs,
    int? HttpStatusCode,
    DateTime LastCheckedUtc,
    string? Error);