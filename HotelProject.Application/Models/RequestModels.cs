using HotelProject.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Models;

public class RequestFilter
{
    public RequestStatus? Status { get; set; }
    public RequestCategory? Category { get; set; }
    public int? RoomId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class RequestListItemDto
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public string? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsOverdue { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public class RequestDetailDto
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public string? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsOverdue { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public List<RequestStatusHistoryDto> StatusHistories { get; set; } = [];
}

public class RequestStatusHistoryDto
{
    public RequestStatus? FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string ChangedByDisplayName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }
}

public class GuestRoomPortalDto
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public List<GuestOpenRequestDto> OpenRequests { get; set; } = [];
}

public class GuestOpenRequestDto
{
    public int Id { get; set; }
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
}

public class CreateGuestRequestCommand
{
    public string AccessToken { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;
}

public class CreateAdminRequestCommand
{
    public int RoomId { get; set; }
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;
    public DateTime DueDateUtc { get; set; }
    public string? AssignedStaffId { get; set; }
}

public class UpdateAdminRequestCommand
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public DateTime DueDateUtc { get; set; }
}


