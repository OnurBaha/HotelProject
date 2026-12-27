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

        public bool IsOpen => Status is RequestStatus.New or RequestStatus.InProgress;
        public bool IsClosed => Status is RequestStatus.Completed or RequestStatus.Cancelled;

        public bool IsOverdue(DateTime utcNow) => IsOpen && DueDate < utcNow;

        public bool CanTransitionTo(RequestStatus targetStatus, bool isAdmin)
        {
            if (IsClosed || Status == targetStatus)
                return false;

            if (targetStatus == RequestStatus.Cancelled)
                return isAdmin;

            return (Status == RequestStatus.New && targetStatus == RequestStatus.InProgress)
                || (Status == RequestStatus.InProgress && targetStatus == RequestStatus.Completed);
        }

        public static DateTime CalculateDefaultDueDate(DateTime createdAtUtc, RequestPriority priority) =>
            priority switch
            {
                RequestPriority.Urgent => createdAtUtc.AddHours(1),
                RequestPriority.High => createdAtUtc.AddHours(2),
                RequestPriority.Normal => createdAtUtc.AddHours(4),
                RequestPriority.Low => createdAtUtc.AddHours(8),
                _ => createdAtUtc.AddHours(4)
            };
    }
}
