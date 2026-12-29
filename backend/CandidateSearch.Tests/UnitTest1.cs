using CandidateSearch.Api;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CandidateSearch.Tests;

public class CandidateSearchTests
{
    [Fact]
    public async Task Database_CanStoreAndRetrieveUsers()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        db.Users.Add(new AppUser
        {
            Name = "Test Candidate",
            Email = "test@example.com",
            PasswordHash = "hashed-password",
            Age = 25,
            Gender = "Female",
            Location = "Kerala",
            Education = "B.Tech",
            TenantId = "company-a",
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.Email == "test@example.com");

        Assert.NotNull(user);
        Assert.Equal("Test Candidate", user.Name);
        Assert.Equal("company-a", user.TenantId);
    }

    [Fact]
    public async Task TenantFilter_ReturnsOnlyUsersFromSameTenant()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        db.Users.AddRange(
            new AppUser
            {
                Name = "Candidate A",
                Email = "a@example.com",
                PasswordHash = "hash",
                Age = 24,
                TenantId = "company-a",
                CreatedAt = DateTime.UtcNow
            },
            new AppUser
            {
                Name = "Candidate B",
                Email = "b@example.com",
                PasswordHash = "hash",
                Age = 26,
                TenantId = "company-b",
                CreatedAt = DateTime.UtcNow
            });

        await db.SaveChangesAsync();

        var results = await db.Users
            .Where(u => u.TenantId == "company-a")
            .ToListAsync();

        Assert.Single(results);
        Assert.Equal("Candidate A", results[0].Name);
    }
}