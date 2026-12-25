using HotelProject.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Domain.Entities
{
    public class RequestStatusHistory
    {
        public int Id { get; set; }

        public int ServiceRequestId { get; set; }
        public ServiceRequest ServiceRequest { get; set; } = null!;

        public RequestStatus? FromStatus { get; set; }
        public RequestStatus ToStatus { get; set; }

        public string? ChangedByUserId { get; set; }
        public AppUser? ChangedByUser { get; set; }

        public string ChangedByDisplayName { get; set; } = string.Empty;

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string? Note { get; set; }
    }
}
