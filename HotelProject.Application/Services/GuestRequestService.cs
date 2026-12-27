using HotelProject.Application.Common;
using HotelProject.Application.Extensions;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelProject.Application.Services;

public class GuestRequestService : IGuestRequestService
{
    private readonly IAppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public GuestRequestService(IAppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<GuestRoomPortalDto>> GetPortalByTokenAsync(
        string accessToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return ServiceResult<GuestRoomPortalDto>.NotFound(ErrorMessages.InvalidRoomLink);

        var token = accessToken.Trim();
        var room = await _context.Rooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AccessToken == token, ct);

        if (room is null)
            return ServiceResult<GuestRoomPortalDto>.NotFound(ErrorMessages.RoomNotFound);

        var openRequests = await _context.ServiceRequests
            .AsNoTracking()
            .Where(r => r.RoomId == room.Id)
            .WhereOpen()
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new GuestOpenRequestDto
            {
                Id = r.Id,
                Category = r.Category,
                Title = r.Title,
                Description = r.Description,
                Priority = r.Priority,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                DueDate = r.DueDate
            })
            .ToListAsync(ct);

        return ServiceResult<GuestRoomPortalDto>.Success(new GuestRoomPortalDto
        {
            RoomId = room.Id,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor,
            AccessToken = room.AccessToken,
            OpenRequests = openRequests
        });
    }

    public async Task<ServiceResult<int>> CreateRequestAsync(
        CreateGuestRequestCommand command,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.AccessToken))
            return ServiceResult<int>.NotFound(ErrorMessages.InvalidRoomLink);

        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult<int>.Failure(ErrorMessages.TitleRequired);

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult<int>.Failure(ErrorMessages.DescriptionRequired);

        var token = command.AccessToken.Trim();
        var room = await _context.Rooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AccessToken == token, ct);

        if (room is null)
            return ServiceResult<int>.NotFound(ErrorMessages.RoomNotFound);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var request = new ServiceRequest
        {
            RoomId = room.Id,
            Category = command.Category,
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            Priority = command.Priority,
            Status = RequestStatus.New,
            CreatedAt = now,
            DueDate = ServiceRequest.CalculateDefaultDueDate(now, command.Priority)
        };

        request.StatusHistories.Add(new RequestStatusHistory
        {
            FromStatus = null,
            ToStatus = RequestStatus.New,
            ChangedByUserId = null,
            ChangedByDisplayName = $"Misafir (Oda {room.RoomNumber})",
            ChangedAt = now,
            Note = "Misafir tarafından oluşturuldu."
        });

        _context.ServiceRequests.Add(request);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<int>.Success(request.Id);
    }
}