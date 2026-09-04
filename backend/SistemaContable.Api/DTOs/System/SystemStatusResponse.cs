namespace SistemaContable.Api.DTOs.System;

public sealed record SystemStatusResponse(
    string Name,
    string Version,
    string Environment,
    DateTimeOffset TimestampUtc);
