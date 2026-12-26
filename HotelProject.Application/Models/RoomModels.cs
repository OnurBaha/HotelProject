using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Models;

public class RoomDto
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public int OpenRequestCount { get; set; }
    public int TotalRequestCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateRoomCommand
{
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
}

public class UpdateRoomCommand
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
}
