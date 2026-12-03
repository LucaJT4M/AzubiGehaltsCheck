using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Infrastructure.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Support;

/// <summary>
/// Eigene, frische Datenbank pro Test. SQLite (in-memory) ist relational, deshalb
/// laufen auch die ExecuteDeleteAsync/ExecuteUpdateAsync-Aufrufe der Controller.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    public const string UserId = "user-1";
    public const string OtherUserId = "user-2";

    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        Context = CreateContext();
        Context.Database.EnsureCreated();
    }

    public ApplicationDbContext Context { get; }

    /// Ein zweiter Kontext auf derselben Datenbank, um zu prüfen ob wirklich gespeichert wurde.
    public ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options);

    public ApplicationUser SeedUser(string id = UserId, string email = "user@example.com")
    {
        var user = new ApplicationUser { Id = id, UserName = email, Email = email };
        Context.Users.Add(user);
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
        return user;
    }

    public Profile SeedProfile(string userId = UserId, Action<Profile>? configure = null)
    {
        var profile = new Profile { UserId = userId };
        configure?.Invoke(profile);
        Context.Profiles.Add(profile);
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
        return profile;
    }

    public Benefit SeedBenefit(Action<Benefit>? configure = null)
    {
        var benefit = new Benefit
        {
            Name = "BAB",
            Description = "Berufsausbildungsbeihilfe",
            ApplicationUrl = "https://example.org/antrag",
            Source = "https://example.org/quelle",
            ValidFrom = new DateOnly(2026, 1, 1),
            IsActive = true
        };
        configure?.Invoke(benefit);
        Context.Benefits.Add(benefit);
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
        return benefit;
    }

    public Result SeedResult(string userId = UserId, string inputs = "{}", DateTime? createdAt = null)
    {
        var result = new Result
        {
            UserId = userId,
            Inputs = inputs,
            SearchOutputs = "{}",
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        Context.Results.Add(result);
        Context.SaveChanges();
        Context.ChangeTracker.Clear();
        return result;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
