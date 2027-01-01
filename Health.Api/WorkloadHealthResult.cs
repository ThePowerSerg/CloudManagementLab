namespace Health.Api;

public record WorkloadHealthResult(
    int EnvironmentId,
    string Customer,
    string CloudProvider,
    string Status,
    double? ResponseTimeMs,
    int? HttpStatusCode,
    DateTime LastCheckedUtc,
    string? Error
);