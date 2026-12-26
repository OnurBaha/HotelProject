using System.Security.Cryptography;
using HotelProject.Application.Common;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelProject.Application.Services;

public class RoomService : IRoomService
{
    private readonly IAppDbContext _context;

    public RoomService(IAppDbContext context)
    {
        _context = context;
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
            return ServiceResult<RoomDto>.Failure("Oda numarası boş olamaz.");

        var normalized = roomNumber.ToLower();
        var exists = await _context.Rooms.AnyAsync(r => r.RoomNumber.ToLower() == normalized, ct);
        if (exists)
            return ServiceResult<RoomDto>.Failure($"'{roomNumber}' numaralı oda zaten mevcut.");

        var room = new Room
        {
            RoomNumber = roomNumber,
            Floor = command.Floor,
            AccessToken = GenerateAccessToken(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync(ct);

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
            return ServiceResult.NotFound("Oda bulunamadı.");

        var roomNumber = command.RoomNumber.Trim();
        if (string.IsNullOrWhiteSpace(roomNumber))
            return ServiceResult.Failure("Oda numarası boş olamaz.");

        var normalized = roomNumber.ToLower();
        var duplicate = await _context.Rooms
            .AnyAsync(r => r.Id != command.Id && r.RoomNumber.ToLower() == normalized, ct);

        if (duplicate)
            return ServiceResult.Failure($"'{roomNumber}' numaralı başka bir oda zaten mevcut.");

        room.RoomNumber = roomNumber;
        room.Floor = command.Floor;

        await _context.SaveChangesAsync(ct);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (room is null)
            return ServiceResult.NotFound("Oda bulunamadı.");

        var hasOpenRequests = await _context.ServiceRequests.AnyAsync(
            r => r.RoomId == id && (r.Status == RequestStatus.New || r.Status == RequestStatus.InProgress),
            ct);

        if (hasOpenRequests)
            return ServiceResult.Failure("Açık talebi olan oda silinemez.");

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync(ct);

        return ServiceResult.Success();
    }

    private static string GenerateAccessToken()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
}