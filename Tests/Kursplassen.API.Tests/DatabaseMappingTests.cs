using Kursplassen.API.Data;
using Kursplassen.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace Kursplassen.API.Tests;

public sealed class DatabaseMappingTests
{
    [Fact]
    public void RegistrationParticipant_IsMappedToDiagramColumn()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var db = new AppDbContext(options);
        var entity = db.Model.FindEntityType(typeof(CourseRegistration));
        Assert.NotNull(entity);
        var property = entity.FindProperty(nameof(CourseRegistration.ParticipantsUserId));
        Assert.NotNull(property);

        Assert.Equal("participant_user_id",
            property.GetColumnName(StoreObjectIdentifier.Table("registrations", null)));
    }
}
