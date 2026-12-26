using HotelProject.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Interfaces
{
    public interface IAppDbContext
    {
        DbSet<Room> Rooms { get; }
        DbSet<ServiceRequest> ServiceRequests { get; }
        DbSet<RequestStatusHistory> RequestStatusHistories { get; }
        DbSet<AppUser> Users { get; }

        void SetOriginalRowVersion(ServiceRequest request, byte[] rowVersion);
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
