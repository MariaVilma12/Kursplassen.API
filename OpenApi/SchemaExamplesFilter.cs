using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Kursplassen.API.OpenApi;

public sealed class SchemaExamplesFilter : ISchemaFilter
{
    private static readonly IReadOnlyDictionary<Type, IReadOnlyDictionary<string, PropertyDocumentation>> Documentation =
        new Dictionary<Type, IReadOnlyDictionary<string, PropertyDocumentation>>
        {
            [typeof(DTOs.RegisterRequest)] = new Dictionary<string, PropertyDocumentation>
            {
                ["email"] = new("Participant email address. Must be a valid email address.", "participant@example.com", "email"),
                ["displayName"] = new("Name displayed to other users.", "Ada Participant"),
                ["password"] = new("Account password. Must contain 5 to 10 characters.", "DemoPass1", "password")
            },
            [typeof(DTOs.LoginRequest)] = new Dictionary<string, PropertyDocumentation>
            {
                ["email"] = new("Email address used when the account was registered.", "participant@example.com", "email"),
                ["password"] = new("Account password.", "DemoPass1", "password")
            },
            [typeof(DTOs.UserResponse)] = new Dictionary<string, PropertyDocumentation>
            {
                ["id"] = new("User identifier.", "a5dd86d2-a9a8-4efb-965e-b5fa24e30c64", "uuid"),
                ["email"] = new("User email address.", "participant@example.com", "email"),
                ["displayName"] = new("Name displayed to other users.", "Ada Participant"),
                ["role"] = new("Account role assigned by the system.", "Participant"),
                ["createdAtUtc"] = new("Account creation time in UTC, using ISO 8601 date-time format.", "2026-06-15T10:30:00Z", "date-time")
            },
            [typeof(DTOs.AuthResponse)] = new Dictionary<string, PropertyDocumentation>
            {
                ["accessToken"] = new("Signed JWT bearer access token. Keep it secret and send it in the Authorization header.", "your.jwt.access-token"),
                ["expiresAtUtc"] = new("Token expiry time in UTC, using ISO 8601 date-time format.", "2026-06-15T11:30:00Z", "date-time"),
                ["user"] = new("The authenticated account's public profile.", new Dictionary<string, string>
                {
                    ["id"] = "a5dd86d2-a9a8-4efb-965e-b5fa24e30c64",
                    ["email"] = "participant@example.com",
                    ["displayName"] = "Ada Participant",
                    ["role"] = "Participant",
                    ["createdAtUtc"] = "2026-06-15T10:30:00Z"
                })
            },
            [typeof(DTOs.CourseRequest)] = new Dictionary<string, PropertyDocumentation>
            {
                ["title"] = new("Course title. Required, 1 to 180 characters.", "Introduction to C#"),
                ["description"] = new("Course description. Required, 1 to 10000 characters.", "Learn the fundamentals of C# and .NET."),
                ["startsAtUtc"] = new("Course start in UTC. Send an ISO 8601 timestamp ending in Z.", "2026-07-15T09:00:00Z", "date-time"),
                ["endsAtUtc"] = new("Course end in UTC. Must be later than startsAtUtc; send an ISO 8601 timestamp ending in Z.", "2026-07-15T12:00:00Z", "date-time"),
                ["location"] = new("Course location. Required, 1 to 180 characters.", "Oslo, Room 204"),
                ["capacity"] = new("Maximum number of active participants. Must be at least 1.", 20, "int64"),
                ["status"] = new("Course status: draft, published, or cancelled.", "published")
            },
            [typeof(DTOs.CourseResponse)] = new Dictionary<string, PropertyDocumentation>
            {
                ["id"] = new("Course identifier.", "a5dd86d2-a9a8-4efb-965e-b5fa24e30c64", "uuid"),
                ["title"] = new("Course title.", "Introduction to C#"),
                ["description"] = new("Course description.", "Learn the fundamentals of C# and .NET."),
                ["startsAtUtc"] = new("Course start in UTC, using ISO 8601 date-time format.", "2026-07-15T09:00:00Z", "date-time"),
                ["endsAtUtc"] = new("Course end in UTC, using ISO 8601 date-time format.", "2026-07-15T12:00:00Z", "date-time"),
                ["location"] = new("Course location.", "Oslo, Room 204"),
                ["capacity"] = new("Maximum number of active participants.", 20, "int64"),
                ["status"] = new("Current course status.", "published"),
                ["registeredParticipants"] = new("Number of active registrations.", 8, "int64"),
                ["availablePlaces"] = new("Remaining places, calculated from capacity and active registrations.", 12, "int64"),
                ["createdAtUtc"] = new("Course creation time in UTC, using ISO 8601 date-time format.", "2026-06-01T08:00:00Z", "date-time"),
                ["updatedAtUtc"] = new("Most recent course update time in UTC, using ISO 8601 date-time format.", "2026-06-02T09:15:00Z", "date-time")
            },
            [typeof(DTOs.RegistrationResponse)] = new Dictionary<string, PropertyDocumentation>
            {
                ["id"] = new("Registration identifier.", "a5dd86d2-a9a8-4efb-965e-b5fa24e30c64", "uuid"),
                ["courseId"] = new("Identifier of the registered course.", "27bd90be-bddb-4ef2-813e-2f04c3a9c503", "uuid"),
                ["participantsUserId"] = new("Identifier of the participant who owns this registration.", "d3ddf06c-40d1-446f-a0d4-0dd8f8a15dbf", "uuid"),
                ["registeredAtUtc"] = new("Registration time in UTC, using ISO 8601 date-time format.", "2026-06-15T10:35:00Z", "date-time"),
                ["cancelledAtUtc"] = new("Cancellation time in UTC, or null while the registration is active.", null, "date-time", true),
                ["courseTitle"] = new("Title of the registered course.", "Introduction to C#")
            },
            [typeof(DTOs.HealthResponse)] = new Dictionary<string, PropertyDocumentation>
            {
                ["status"] = new("Overall health status.", "Healthy"),
                ["checks"] = new("Health status of each registered dependency.", new Dictionary<string, string> { ["mysql"] = "Healthy" })
            }
        };

    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (!Documentation.TryGetValue(context.Type, out var fields))
            return;

        foreach (var (name, documentation) in fields)
        {
            if (!schema.Properties.TryGetValue(name, out var property))
                continue;

            if (property.Reference is not null)
            {
                var reference = property.Reference;
                property.Reference = null;
                property.AllOf = [new OpenApiSchema { Reference = reference }];
            }

            property.Description = documentation.Description;
            if (documentation.Format is not null)
                property.Format = documentation.Format;
            if (documentation.Example is null && !documentation.IncludeNullExample)
                continue;

            if (documentation.Example is not null || documentation.IncludeNullExample)
                property.Example = documentation.Example switch
                {
                    null => new OpenApiNull(),
                    IReadOnlyDictionary<string, string> values => ToOpenApiObject(values),
                    string value => new OpenApiString(value),
                    int value => new OpenApiInteger(value),
                    long value => new OpenApiLong(value),
                    _ => property.Example
                };
        }

        if (context.Type == typeof(DTOs.CourseRequest) &&
            schema.Properties.TryGetValue("status", out var status))
        {
            status.Enum =
            [
                new OpenApiString("draft"),
                new OpenApiString("published"),
                new OpenApiString("cancelled")
            ];
        }
    }

    private sealed record PropertyDocumentation(
        string Description,
        object? Example = null,
        string? Format = null,
        bool IncludeNullExample = false);

    private static OpenApiObject ToOpenApiObject(IReadOnlyDictionary<string, string> values)
    {
        var result = new OpenApiObject();
        foreach (var (key, value) in values)
            result[key] = new OpenApiString(value);
        return result;
    }
}
