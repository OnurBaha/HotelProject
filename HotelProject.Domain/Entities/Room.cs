using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Domain.Entities
{
    public class Room
    {
        public int Id { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public int Floor { get; set; }

        public string AccessToken { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ServiceRequest> Requests { get; set; } = [];
    }
}
