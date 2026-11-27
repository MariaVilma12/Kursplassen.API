namespace Kursplassen.API.DTOs;

public sealed record HealthResponse(string Status, IReadOnlyDictionary<string, string> Checks);
