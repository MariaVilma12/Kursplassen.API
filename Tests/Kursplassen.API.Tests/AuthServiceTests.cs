using Kursplassen.API.Data;
using Kursplassen.API.DTOs;
using Kursplassen.API.Models;
using Kursplassen.API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kursplassen.API.Tests;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_AssignsParticipantRoleAndStoresHashedPassword()
    {
        await using var db = CreateDbContext();
        var passwordHasher = new PasswordHasher<User>();
        var service = new AuthService(
            db, passwordHasher, new StubTokenService(), NullLogger<AuthService>.Instance);

        var response = await service.RegisterAsync(
            new RegisterRequest("New.Participant@example.com", "New Participant", "DemoPass1"),
            CancellationToken.None);

        var savedUser = await db.Users.SingleAsync();
        Assert.Equal("Participant", response.User.Role);
        Assert.Equal(UserRole.Participant, savedUser.Role);
        Assert.NotEqual("DemoPass1", savedUser.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            passwordHasher.VerifyHashedPassword(savedUser, savedUser.PasswordHash, "DemoPass1"));
    }

    [Fact]
    public async Task RegisterAsync_RejectsAnEmailThatAlreadyExists()
    {
        await using var db = CreateDbContext();
        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "existing@example.com",
            DisplayName = "Existing User",
            PasswordHash = "already-hashed",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new AuthService(
            db, new PasswordHasher<User>(), new StubTokenService(), NullLogger<AuthService>.Instance);

        var exception = await Assert.ThrowsAsync<ApiException>(() => service.RegisterAsync(
            new RegisterRequest("EXISTING@example.com", "Another User", "DemoPass1"),
            CancellationToken.None));

        Assert.Equal(409, exception.StatusCode);
        Assert.Equal(1, await db.Users.CountAsync());
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private sealed class StubTokenService : ITokenService
    {
        public (string Token, DateTime ExpiresAtUtc) CreateToken(User user) =>
            ("unit-test-token", DateTime.UtcNow.AddHours(1));
    }
}
