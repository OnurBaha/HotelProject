using HotelProject.Application.Common;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Services;

public class RequestService:IRequestService
{
    private readonly IAppDbContext _context;

    public RequestService(IAppDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<GuestRoomPortalDto>> GetGuestPortalByTokenAsync(
        string accessToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return ServiceResult<GuestRoomPortalDto>.NotFound("Geçersiz oda bağlantısı.");

        var token = accessToken.Trim();
        var room = await _context.Rooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AccessToken == token, ct);

        if (room is null)
            return ServiceResult<GuestRoomPortalDto>.NotFound("Oda bulunamadı.");

        var openRequests = await _context.ServiceRequests
            .AsNoTracking()
            .Where(r => r.RoomId == room.Id &&
                        (r.Status == RequestStatus.New || r.Status == RequestStatus.InProgress))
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

    public async Task<ServiceResult<int>> CreateGuestRequestAsync(
        CreateGuestRequestCommand command,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.AccessToken))
            return ServiceResult<int>.NotFound("Geçersiz oda bağlantısı.");

        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult<int>.Failure("Talep başlığı zorunludur.");

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult<int>.Failure("Talep açıklaması zorunludur.");

        var token = command.AccessToken.Trim();
        var room = await _context.Rooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AccessToken == token, ct);

        if (room is null)
            return ServiceResult<int>.NotFound("Oda bulunamadı.");

        var now = DateTime.UtcNow;
        var request = new ServiceRequest
        {
            RoomId = room.Id,
            Category = command.Category,
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            Priority = command.Priority,
            Status = RequestStatus.New,
            CreatedAt = now,
            DueDate = CalculateDefaultDueDate(now, command.Priority)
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

    public async Task<PagedResult<RequestListItemDto>> GetPagedAsync(
        RequestFilter filter,
        string currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 50 ? 10 : filter.PageSize;
        var now = DateTime.UtcNow;

        IQueryable<ServiceRequest> query = _context.ServiceRequests.AsNoTracking();

        if (!isAdmin)
        {
            query = query.Where(r => r.AssignedStaffId == currentUserId || r.AssignedStaffId == null);
        }

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        if (filter.Category.HasValue)
            query = query.Where(r => r.Category == filter.Category.Value);

        if (filter.RoomId.HasValue)
            query = query.Where(r => r.RoomId == filter.RoomId.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RequestListItemDto
            {
                Id = r.Id,
                RoomId = r.RoomId,
                RoomNumber = r.Room.RoomNumber,
                Category = r.Category,
                Title = r.Title,
                Priority = r.Priority,
                Status = r.Status,
                AssignedStaffId = r.AssignedStaffId,
                AssignedStaffName = r.AssignedStaff != null ? r.AssignedStaff.FullName : null,
                CreatedAt = r.CreatedAt,
                DueDate = r.DueDate,
                CompletedAt = r.CompletedAt,
                IsOverdue = (r.Status == RequestStatus.New || r.Status == RequestStatus.InProgress)
                            && r.DueDate < now,
                RowVersion = r.RowVersion
            })
            .ToListAsync(ct);

        return new PagedResult<RequestListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ServiceResult<RequestDetailDto>> GetDetailAsync(
        int requestId,
        string currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.AssignedStaff)
            .Include(r => r.StatusHistories)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct);

        if (request is null)
            return ServiceResult<RequestDetailDto>.NotFound("Talep bulunamadı.");

        if (!isAdmin && request.AssignedStaffId is not null && request.AssignedStaffId != currentUserId)
            return ServiceResult<RequestDetailDto>.Forbidden("Başka bir personele atanmış talebe erişim yetkiniz yoktur.");

        var dto = new RequestDetailDto
        {
            Id = request.Id,
            RoomId = request.RoomId,
            RoomNumber = request.Room.RoomNumber,
            Category = request.Category,
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            Status = request.Status,
            AssignedStaffId = request.AssignedStaffId,
            AssignedStaffName = request.AssignedStaff?.FullName,
            CreatedAt = request.CreatedAt,
            DueDate = request.DueDate,
            CompletedAt = request.CompletedAt,
            IsOverdue = (request.Status == RequestStatus.New || request.Status == RequestStatus.InProgress)
                        && request.DueDate < now,
            RowVersion = request.RowVersion,
            StatusHistories = request.StatusHistories
                .OrderBy(h => h.ChangedAt)
                .ThenBy(h => h.Id)
                .Select(h => new RequestStatusHistoryDto
                {
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    ChangedByDisplayName = h.ChangedByDisplayName,
                    ChangedAt = h.ChangedAt,
                    Note = h.Note
                })
                .ToList()
        };

        return ServiceResult<RequestDetailDto>.Success(dto);
    }

    public async Task<ServiceResult<int>> CreateAdminRequestAsync(
        CreateAdminRequestCommand command,
        string adminUserId,
        string adminDisplayName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult<int>.Failure("Talep başlığı zorunludur.");

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult<int>.Failure("Talep açıklaması zorunludur.");

        var roomExists = await _context.Rooms.AnyAsync(r => r.Id == command.RoomId, ct);
        if (!roomExists)
            return ServiceResult<int>.NotFound("Seçilen oda bulunamadı.");

        string? assignedStaffId = string.IsNullOrWhiteSpace(command.AssignedStaffId)
            ? null
            : command.AssignedStaffId.Trim();

        if (assignedStaffId is not null)
        {
            var staffExists = await _context.Users.AnyAsync(u => u.Id == assignedStaffId, ct);
            if (!staffExists)
                return ServiceResult<int>.NotFound("Seçilen personel bulunamadı.");
        }

        var now = DateTime.UtcNow;
        var dueDate = command.DueDateUtc == default
            ? CalculateDefaultDueDate(now, command.Priority)
            : command.DueDateUtc;

        var request = new ServiceRequest
        {
            RoomId = command.RoomId,
            Category = command.Category,
            Title = command.Title.Trim(),
            Description = command.Description.Trim(),
            Priority = command.Priority,
            Status = RequestStatus.New,
            AssignedStaffId = assignedStaffId,
            CreatedAt = now,
            DueDate = dueDate
        };

        request.StatusHistories.Add(new RequestStatusHistory
        {
            FromStatus = null,
            ToStatus = RequestStatus.New,
            ChangedByUserId = adminUserId,
            ChangedByDisplayName = adminDisplayName,
            ChangedAt = now,
            Note = "Yönetici tarafından oluşturuldu."
        });

        _context.ServiceRequests.Add(request);
        await _context.SaveChangesAsync(ct);

        return ServiceResult<int>.Success(request.Id);
    }

    public async Task<ServiceResult> UpdateAdminRequestAsync(
        UpdateAdminRequestCommand command,
        CancellationToken ct = default)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(r => r.Id == command.Id, ct);
        if (request is null)
            return ServiceResult.NotFound("Talep bulunamadı.");

        if (request.Status is RequestStatus.Completed or RequestStatus.Cancelled)
            return ServiceResult.Failure("Tamamlanan veya iptal edilen talep bir daha değiştirilemez.");

        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult.Failure("Talep başlığı zorunludur.");

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult.Failure("Talep açıklaması zorunludur.");

        var roomExists = await _context.Rooms.AnyAsync(r => r.Id == command.RoomId, ct);
        if (!roomExists)
            return ServiceResult.NotFound("Seçilen oda bulunamadı.");

        request.RoomId = command.RoomId;
        request.Category = command.Category;
        request.Title = command.Title.Trim();
        request.Description = command.Description.Trim();
        request.Priority = command.Priority;
        request.DueDate = command.DueDateUtc;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict("Talep başka bir kullanıcı tarafından güncellendi. Lütfen sayfayı yenileyin.");
        }
    }

    public async Task<ServiceResult> AssignStaffAsync(
        int requestId,
        string staffUserId,
        CancellationToken ct = default)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct);
        if (request is null)
            return ServiceResult.NotFound("Talep bulunamadı.");

        if (request.Status is RequestStatus.Completed or RequestStatus.Cancelled)
            return ServiceResult.Failure("Tamamlanan veya iptal edilen talebe personel atanamaz.");

        if (string.IsNullOrWhiteSpace(staffUserId))
            return ServiceResult.Failure("Lütfen atanacak personeli seçin.");

        var staffExists = await _context.Users.AnyAsync(u => u.Id == staffUserId, ct);
        if (!staffExists)
            return ServiceResult.NotFound("Seçilen personel bulunamadı.");

        request.AssignedStaffId = staffUserId;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict("Talep başka bir kullanıcı tarafından güncellendi. Lütfen sayfayı yenileyin.");
        }
    }

    public async Task<ServiceResult> ClaimAsync(
        int requestId,
        string staffUserId,
        byte[]? expectedRowVersion = null,
        CancellationToken ct = default)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct);
        if (request is null)
            return ServiceResult.NotFound("Talep bulunamadı.");

        if (request.Status is RequestStatus.Completed or RequestStatus.Cancelled)
            return ServiceResult.Failure("Tamamlanan veya iptal edilen talep üzerine alınamaz.");

        if (request.AssignedStaffId is not null)
        {
            var message = request.AssignedStaffId == staffUserId
                ? "Bu talep zaten sizin üzerinizde."
                : "Bu talep başka bir personel tarafından üzerine alınmış.";
            return ServiceResult.Conflict(message);
        }

        if (expectedRowVersion is { Length: > 0 })
        {
            _context.SetOriginalRowVersion(request, expectedRowVersion);
        }

        request.AssignedStaffId = staffUserId;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict("Bu talep az önce başka bir personel tarafından üzerine alındı. Lütfen sayfayı yenileyin.");
        }
    }

    public async Task<ServiceResult> ChangeStatusAsync(
        int requestId,
        RequestStatus newStatus,
        string actorUserId,
        string actorDisplayName,
        bool isAdmin,
        string? note = null,
        CancellationToken ct = default)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct);
        if (request is null)
            return ServiceResult.NotFound("Talep bulunamadı.");

        if (!isAdmin)
        {
            if (request.AssignedStaffId is not null && request.AssignedStaffId != actorUserId)
                return ServiceResult.Forbidden("Başka bir personele atanmış talebin durumunu değiştiremezsiniz.");

            if (request.AssignedStaffId is null)
                return ServiceResult.Failure("Durum değiştirmeden önce talebi üzerinize almalısınız.");
        }

        if (request.Status is RequestStatus.Completed or RequestStatus.Cancelled)
            return ServiceResult.Failure("Tamamlanan veya iptal edilen talep bir daha değiştirilemez.");

        if (request.Status == newStatus)
            return ServiceResult.Failure("Talep zaten seçilen durumda.");

        if (newStatus == RequestStatus.Cancelled)
        {
            if (!isAdmin)
                return ServiceResult.Forbidden("Sadece yönetici bir talebi iptal edebilir.");
        }
        else
        {
            var isValidTransition =
                (request.Status == RequestStatus.New && newStatus == RequestStatus.InProgress) ||
                (request.Status == RequestStatus.InProgress && newStatus == RequestStatus.Completed);

            if (!isValidTransition)
                return ServiceResult.Failure("Durum sırası Yeni → Devam Ediyor → Tamamlandı şeklindedir; adım atlanamaz veya geri alınamaz.");
        }

        var oldStatus = request.Status;
        var now = DateTime.UtcNow;

        request.Status = newStatus;

        if (newStatus == RequestStatus.Completed)
        {
            request.CompletedAt = now;
        }

        _context.RequestStatusHistories.Add(new RequestStatusHistory
        {
            ServiceRequestId = request.Id,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            ChangedByUserId = actorUserId,
            ChangedByDisplayName = actorDisplayName,
            ChangedAt = now,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict("Talep başka bir kullanıcı tarafından güncellendi. Lütfen sayfayı yenileyin.");
        }
    }

    private static DateTime CalculateDefaultDueDate(DateTime createdAtUtc, RequestPriority priority) =>
        priority switch
        {
            RequestPriority.Urgent => createdAtUtc.AddHours(1),
            RequestPriority.High => createdAtUtc.AddHours(2),
            RequestPriority.Normal => createdAtUtc.AddHours(4),
            RequestPriority.Low => createdAtUtc.AddHours(8),
            _ => createdAtUtc.AddHours(4)
        };
}
