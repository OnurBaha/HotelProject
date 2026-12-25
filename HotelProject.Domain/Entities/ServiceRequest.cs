using HotelProject.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Domain.Entities
{
    public class ServiceRequest
    {
        public int Id { get; set; }

        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;

        public RequestCategory Category { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public RequestPriority Priority { get; set; } = RequestPriority.Normal;
        public RequestStatus Status { get; set; } = RequestStatus.New;

        public string? AssignedStaffId { get; set; }
        public AppUser? AssignedStaff { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        public DateTime? CompletedAt { get; set; }

        public byte[] RowVersion { get; set; } = [];

        public ICollection<RequestStatusHistory> StatusHistories { get; set; } = [];
    }
}
