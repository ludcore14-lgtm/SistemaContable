namespace SistemaContable.Api.Configuration;

public sealed class ApplicationSettings
{
    public const string SectionName = "Application";

    public string Name { get; init; } = "SistemaContable API";
    public string Version { get; init; } = "0.1.0";
}
