namespace Health.Api;

public record WorkloadTarget(
    int EnvironmentId,
    string Customer,
    string CloudProvider,
    string Url
);
