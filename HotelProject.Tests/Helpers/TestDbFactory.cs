using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using HotelProject.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using HotelProject.Domain.Constants;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Tests.Helpers;

public class TestAppDbContext : AppDbContext
{
    public TestAppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ServiceRequest>()
            .Property(r => r.RowVersion)
            .ValueGeneratedNever()
            .IsConcurrencyToken();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ServiceRequest>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(r => r.RowVersion).CurrentValue = Guid.NewGuid().ToByteArray();
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public TestAppDbContext CreateContext() => new(_options);

    public async Task<Room> SeedRoomAsync(string roomNumber = "101", int floor = 1)
    {
        using var context = CreateContext();
        var room = new Room
        {
            RoomNumber = roomNumber,
            Floor = floor,
            AccessToken = Guid.NewGuid().ToString("N")
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        return room;
    }

    public async Task<AppUser> SeedUserAsync(string email, string fullName, string roleName = AppRoles.Staff)
    {
        using var context = CreateContext();

        var role = await context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role is null)
        {
            role = new IdentityRole(roleName)
            {
                NormalizedName = roleName.ToUpperInvariant()
            };
            context.Roles.Add(role);
            await context.SaveChangesAsync();
        }

        var user = new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = user.Id,
            RoleId = role.Id
        });
        await context.SaveChangesAsync();

        return user;
    }

    public async Task<ServiceRequest> SeedRequestAsync(
        int roomId,
        RequestStatus status = RequestStatus.New,
        string? assignedStaffId = null,
        RequestCategory category = RequestCategory.Towel,
        DateTime? dueDate = null)
    {
        using var context = CreateContext();
        var request = new ServiceRequest
        {
            RoomId = roomId,
            Category = category,
            Title = "Test Talebi",
            Description = "Test açıklama",
            Priority = RequestPriority.Normal,
            Status = status,
            AssignedStaffId = assignedStaffId,
            CreatedAt = DateTime.UtcNow,
            DueDate = dueDate ?? DateTime.UtcNow.AddHours(2),
            CompletedAt = status == RequestStatus.Completed ? DateTime.UtcNow : null
        };
        context.ServiceRequests.Add(request);
        await context.SaveChangesAsync();
        return request;
    }

    public void Dispose() => _connection.Dispose();
}

public sealed class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public FakeTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
}
