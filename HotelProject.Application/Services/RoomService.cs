using HotelProject.Application.Common;
using HotelProject.Application.Extensions;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace HotelProject.Application.Services;

public class RoomService : IRoomService
{
    private readonly IAppDbContext _context;
    private readonly IAccessTokenGenerator _tokenGenerator;
    private readonly TimeProvider _timeProvider;

    public RoomService(IAppDbContext context, IAccessTokenGenerator tokenGenerator, TimeProvider timeProvider)
    {
        _context = context;
        _tokenGenerator = tokenGenerator;
        _timeProvider = timeProvider;
    }

    public async Task<List<RoomDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .Select(r => new RoomDto
            {
                Id = r.Id,
                RoomNumber = r.RoomNumber,
                Floor = r.Floor,
                AccessToken = r.AccessToken,
                OpenRequestCount = r.Requests.Count(req =>
                    req.Status == RequestStatus.New || req.Status == RequestStatus.InProgress),
                TotalRequestCount = r.Requests.Count,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<RoomDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Rooms
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoomDto
            {
                Id = r.Id,
                RoomNumber = r.RoomNumber,
                Floor = r.Floor,
                AccessToken = r.AccessToken,
                OpenRequestCount = r.Requests.Count(req =>
                    req.Status == RequestStatus.New || req.Status == RequestStatus.InProgress),
                TotalRequestCount = r.Requests.Count,
                CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ServiceResult<RoomDto>> CreateAsync(CreateRoomCommand command, CancellationToken ct = default)
    {
        var roomNumber = command.RoomNumber.Trim();
        if (string.IsNullOrWhiteSpace(roomNumber))
            return ServiceResult<RoomDto>.Failure(ErrorMessages.RoomNumberRequired);

        var normalized = roomNumber.ToLower();
        var exists = await _context.Rooms.AnyAsync(r => r.RoomNumber.ToLower() == normalized, ct);
        if (exists)
            return ServiceResult<RoomDto>.Failure(ErrorMessages.RoomAlreadyExists(roomNumber));

        var room = new Room
        {
            RoomNumber = roomNumber,
            Floor = command.Floor,
            AccessToken = _tokenGenerator.Generate(),
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        _context.Rooms.Add(room);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return ServiceResult<RoomDto>.Conflict(ErrorMessages.RoomAlreadyExists(roomNumber));
        }

        return ServiceResult<RoomDto>.Success(new RoomDto
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor,
            AccessToken = room.AccessToken,
            CreatedAt = room.CreatedAt
        });
    }

    public async Task<ServiceResult> UpdateAsync(UpdateRoomCommand command, CancellationToken ct = default)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == command.Id, ct);
        if (room is null)
            return ServiceResult.NotFound(ErrorMessages.RoomNotFound);

        var roomNumber = command.RoomNumber.Trim();
        if (string.IsNullOrWhiteSpace(roomNumber))
            return ServiceResult.Failure(ErrorMessages.RoomNumberRequired);

        var normalized = roomNumber.ToLower();
        var duplicate = await _context.Rooms
            .AnyAsync(r => r.Id != command.Id && r.RoomNumber.ToLower() == normalized, ct);

        if (duplicate)
            return ServiceResult.Failure(ErrorMessages.RoomAlreadyExists(roomNumber));

        room.RoomNumber = roomNumber;
        room.Floor = command.Floor;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Conflict(ErrorMessages.RoomAlreadyExists(roomNumber));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (room is null)
            return ServiceResult.NotFound(ErrorMessages.RoomNotFound);

        var hasOpenRequests = await _context.ServiceRequests
            .Where(r => r.RoomId == id)
            .WhereOpen()
            .AnyAsync(ct);

        if (hasOpenRequests)
            return ServiceResult.Failure(ErrorMessages.RoomHasOpenRequests);

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync(ct);

        return ServiceResult.Success();
    }
}