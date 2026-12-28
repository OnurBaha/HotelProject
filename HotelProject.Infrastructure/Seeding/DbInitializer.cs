using HotelProject.Infrastructure.Persistence;
using HotelProject.Domain.Constants;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HotelProject.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Infrastructure.Seeding
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            if (EF.IsDesignTime)
                return;

            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var tokenGenerator = scope.ServiceProvider.GetRequiredService<IAccessTokenGenerator>();
            await context.Database.MigrateAsync();


            string[] roles = [AppRoles.Admin, AppRoles.Staff];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }


            var adminEmail = config["SeedData:AdminEmail"] ?? "admin@hotel.local";
            var adminPassword = config["SeedData:AdminPassword"] ?? "Admin123!";
            var admin = await EnsureUserAsync(userManager, adminEmail, "Sistem Yöneticisi", adminPassword, AppRoles.Admin);

 
            var staffPassword = config["SeedData:StaffPassword"] ?? "Staff123!";
            var staff1 = await EnsureUserAsync(userManager, "ayse@hotel.local", "Ayşe Demir", staffPassword, AppRoles.Staff);
            var staff2 = await EnsureUserAsync(userManager, "mehmet@hotel.local", "Mehmet Kaya", staffPassword, AppRoles.Staff);

  
            if (!await context.Rooms.AnyAsync())
            {
                var rooms = new List<Room>
            {
                new() { RoomNumber = "101", Floor = 1, AccessToken = tokenGenerator.Generate() },
                new() { RoomNumber = "102", Floor = 1, AccessToken = tokenGenerator.Generate() },
                new() { RoomNumber = "201", Floor = 2, AccessToken = tokenGenerator.Generate() },
                new() { RoomNumber = "202", Floor = 2, AccessToken = tokenGenerator.Generate() }
            };

                context.Rooms.AddRange(rooms);
                await context.SaveChangesAsync();
            }


            if (!await context.ServiceRequests.AnyAsync())
            {
                var rooms = await context.Rooms.OrderBy(r => r.RoomNumber).ToListAsync();
                var now = DateTime.UtcNow;

                var req1 = new ServiceRequest
                {
                    RoomId = rooms[0].Id,
                    Category = RequestCategory.Towel,
                    Title = "Ekstra banyo havlusu",
                    Description = "Odaya 2 adet ekstra büyük banyo havlusu rica ediyoruz.",
                    Priority = RequestPriority.Normal,
                    Status = RequestStatus.New,
                    CreatedAt = now.AddMinutes(-20),
                    DueDate = now.AddHours(3),
                    StatusHistories =
                    [
                        new RequestStatusHistory
                    {
                        FromStatus = null,
                        ToStatus = RequestStatus.New,
                        ChangedByDisplayName = $"Misafir (Oda {rooms[0].RoomNumber})",
                        ChangedAt = now.AddMinutes(-20),
                        Note = "Misafir tarafından oluşturuldu."
                    }
                    ]
                };

                var req2 = new ServiceRequest
                {
                    RoomId = rooms[1].Id, // Oda 102 - Gecikmiş açık talep örneği
                    Category = RequestCategory.Maintenance,
                    Title = "Klima soğutmuyor",
                    Description = "Oda kliması 18 derecede olmasına rağmen sıcak üflüyor.",
                    Priority = RequestPriority.High,
                    Status = RequestStatus.InProgress,
                    AssignedStaffId = staff1.Id,
                    CreatedAt = now.AddHours(-5),
                    DueDate = now.AddHours(-1),
                    StatusHistories =
                    [
                        new RequestStatusHistory
                    {
                        FromStatus = null,
                        ToStatus = RequestStatus.New,
                        ChangedByDisplayName = $"Misafir (Oda {rooms[1].RoomNumber})",
                        ChangedAt = now.AddHours(-5),
                        Note = "Misafir tarafından oluşturuldu."
                    },
                    new RequestStatusHistory
                    {
                        FromStatus = RequestStatus.New,
                        ToStatus = RequestStatus.InProgress,
                        ChangedByUserId = staff1.Id,
                        ChangedByDisplayName = staff1.FullName,
                        ChangedAt = now.AddHours(-4),
                        Note = "Personel talep üzerinde çalışmaya başladı."
                    }
                    ]
                };

                var req3 = new ServiceRequest
                {
                    RoomId = rooms[2].Id, 
                    Category = RequestCategory.Cleaning,
                    Title = "Acil oda temizliği",
                    Description = "Masaya kahve döküldü, hızlı temizlik rica ediyoruz.",
                    Priority = RequestPriority.Urgent,
                    Status = RequestStatus.New,
                    CreatedAt = now.AddHours(-2),
                    DueDate = now.AddMinutes(-30),
                    StatusHistories =
                    [
                        new RequestStatusHistory
                    {
                        FromStatus = null,
                        ToStatus = RequestStatus.New,
                        ChangedByDisplayName = $"Misafir (Oda {rooms[2].RoomNumber})",
                        ChangedAt = now.AddHours(-2),
                        Note = "Misafir tarafından oluşturuldu."
                    }
                    ]
                };

                var req4 = new ServiceRequest
                {
                    RoomId = rooms[3].Id,
                    Category = RequestCategory.RoomService,
                    Title = "Su talebi",
                    Description = "2 şişe içme suyu rica ediyoruz.",
                    Priority = RequestPriority.Low,
                    Status = RequestStatus.Completed,
                    AssignedStaffId = staff2.Id,
                    CreatedAt = now.AddHours(-6),
                    DueDate = now.AddHours(-2),
                    CompletedAt = now.AddHours(-4),
                    StatusHistories =
                    [
                        new RequestStatusHistory
                    {
                        FromStatus = null,
                        ToStatus = RequestStatus.New,
                        ChangedByUserId = admin.Id,
                        ChangedByDisplayName = admin.FullName,
                        ChangedAt = now.AddHours(-6),
                        Note = "Yönetici tarafından oluşturuldu."
                    },
                    new RequestStatusHistory
                    {
                        FromStatus = RequestStatus.New,
                        ToStatus = RequestStatus.InProgress,
                        ChangedByUserId = staff2.Id,
                        ChangedByDisplayName = staff2.FullName,
                        ChangedAt = now.AddHours(-5),
                        Note = "İşleme alındı."
                    },
                    new RequestStatusHistory
                    {
                        FromStatus = RequestStatus.InProgress,
                        ToStatus = RequestStatus.Completed,
                        ChangedByUserId = staff2.Id,
                        ChangedByDisplayName = staff2.FullName,
                        ChangedAt = now.AddHours(-4),
                        Note = "Talep tamamlandı."
                    }
                    ]
                };

                context.ServiceRequests.AddRange(req1, req2, req3, req4);
                await context.SaveChangesAsync();
            }
        }

        private static async Task<AppUser> EnsureUserAsync(
            UserManager<AppUser> userManager,
            string email,
            string fullName,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Seed kullanıcı oluşturulamadı ({email}): {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        
    }
}
