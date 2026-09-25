namespace SistemaContable.Api.Configuration;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "SistemaContable.Api";

    public string Audience { get; init; } = "SistemaContable.Frontend";

    public string Key { get; init; } = string.Empty;

    public int ExpirationMinutes { get; init; } = 60;
}