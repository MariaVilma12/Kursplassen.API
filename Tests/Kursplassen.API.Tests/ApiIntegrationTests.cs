using System.Net;
using System.Net.Http.Json;
using Kursplassen.API.Data;
using Kursplassen.API.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Kursplassen.API.Tests;

public sealed class ApiIntegrationTests
{
    [Fact]
    public async Task RegisterEndpoint_CreatesParticipantAndReturnsJwt()
    {
        using var environment = new TestEnvironment(new Dictionary<string, string?>
        {
            ["ConnectionStrings__Kursplassen"] = "Server=localhost;Database=not-used;User=not-used;Password=not-used;",
            ["Jwt__Key"] = "integration-test-key-at-least-32-bytes-long",
            ["Jwt__Issuer"] = "Kursplassen.API",
            ["Jwt__Audience"] = "Kursplassen"
        });
        await using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();

        await using (var initialScope = factory.Services.CreateAsyncScope())
        {
            var initialDb = initialScope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Empty(await initialDb.Users.ToListAsync());
            Assert.Empty(await initialDb.Courses.ToListAsync());
        }

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "integration@example.com",
            displayName = "Integration Participant",
            password = "DemoPass1"
        });

        Assert.True(response.StatusCode == HttpStatusCode.Created,
            $"Expected 201 Created, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authResponse);
        Assert.Equal("Participant", authResponse.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(authResponse.AccessToken));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var savedUser = await db.Users.SingleAsync();
        Assert.NotEqual("DemoPass1", savedUser.PasswordHash);
    }

    private sealed class InMemoryApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"api-integration-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }

    private sealed class TestEnvironment : IDisposable
    {
        private readonly Dictionary<string, string?> _originalValues;

        public TestEnvironment(IReadOnlyDictionary<string, string?> values)
        {
            _originalValues = values.Keys.ToDictionary(
                    key => key, Environment.GetEnvironmentVariable);
            foreach (var (key, value) in values)
                    Environment.SetEnvironmentVariable(key, value);
        }

        public void Dispose()
        {
            foreach (var (key, value) in _originalValues)
                    Environment.SetEnvironmentVariable(key, value);
        }
    }
}
