using HotelProject.Application.Interfaces;
using HotelProject.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<AppUser>, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<RequestStatusHistory> RequestStatusHistories => Set<RequestStatusHistory>();

    public void SetOriginalRowVersion(ServiceRequest request, byte[] rowVersion)
    {
        Entry(request).Property(r => r.RowVersion).OriginalValue = rowVersion;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(100);
        });

        builder.Entity<Room>(entity =>
        {
            entity.Property(r => r.RoomNumber)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(r => r.AccessToken)
                .IsRequired()
                .HasMaxLength(64);

            // Aynı oda numarası ve aynı misafir link kodu iki kez kullanılamaz
            entity.HasIndex(r => r.RoomNumber).IsUnique();
            entity.HasIndex(r => r.AccessToken).IsUnique();
        });

        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(r => r.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(r => r.Description)
                .IsRequired()
                .HasMaxLength(2000);

            // 4. İş Kuralı için SQL Server rowversion kolonu
            entity.Property(r => r.RowVersion)
                .IsRowVersion();

            // Açık talebi olmayan oda silindiğinde geçmiş kapalı talepler FK hatası vermesin
            // (Açık talebi olan odanın silinmesini servis katmanında Kural 5 engelleyecek)
            entity.HasOne(r => r.Room)
                .WithMany(room => room.Requests)
                .HasForeignKey(r => r.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.AssignedStaff)
                .WithMany(u => u.AssignedRequests)
                .HasForeignKey(r => r.AssignedStaffId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veritabanı seviyesinde filtreleme performansı için indeksler
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.Category);
            entity.HasIndex(r => r.RoomId);
        });

        builder.Entity<RequestStatusHistory>(entity =>
        {
            entity.Property(h => h.ChangedByDisplayName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(h => h.Note)
                .HasMaxLength(500);

            entity.HasOne(h => h.ServiceRequest)
                .WithMany(r => r.StatusHistories)
                .HasForeignKey(h => h.ServiceRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(h => h.ChangedByUser)
                .WithMany()
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
