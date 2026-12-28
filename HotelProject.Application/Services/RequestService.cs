using HotelProject.Application.Common;
using HotelProject.Application.Interfaces;
using HotelProject.Application.Models;
using HotelProject.Domain.Constants;
using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Services;

public class RequestService : IRequestService
{
    private readonly IAppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RequestService(IAppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<PagedResult<RequestListItemDto>> GetPagedAsync(
        RequestFilter filter,
        string currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 50 ? 10 : filter.PageSize;
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        IQueryable<ServiceRequest> query = _context.ServiceRequests.AsNoTracking();

        if (!isAdmin)
            query = query.Where(r => r.AssignedStaffId == currentUserId || r.AssignedStaffId == null);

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
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.AssignedStaff)
            .Include(r => r.StatusHistories)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct);

        if (request is null)
            return ServiceResult<RequestDetailDto>.NotFound(ErrorMessages.RequestNotFound);

        if (!isAdmin && request.AssignedStaffId is not null && request.AssignedStaffId != currentUserId)
            return ServiceResult<RequestDetailDto>.Forbidden(ErrorMessages.ForbiddenRequestAccess);

        return ServiceResult<RequestDetailDto>.Success(new RequestDetailDto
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
            IsOverdue = request.IsOverdue(now),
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
        });
    }

    public async Task<ServiceResult<int>> CreateAdminRequestAsync(
        CreateAdminRequestCommand command,
        string adminUserId,
        string adminDisplayName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult<int>.Failure(ErrorMessages.TitleRequired);

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult<int>.Failure(ErrorMessages.DescriptionRequired);

        if (!await _context.Rooms.AnyAsync(r => r.Id == command.RoomId, ct))
            return ServiceResult<int>.NotFound(ErrorMessages.SelectedRoomNotFound);

        string? assignedStaffId = string.IsNullOrWhiteSpace(command.AssignedStaffId)
            ? null
            : command.AssignedStaffId.Trim();

        if (assignedStaffId is not null)
        {
            if (!await _context.Users.AnyAsync(u => u.Id == assignedStaffId, ct))
                return ServiceResult<int>.NotFound(ErrorMessages.SelectedStaffNotFound);

            if (!await IsStaffUserAsync(assignedStaffId, ct))
                return ServiceResult<int>.Failure(ErrorMessages.AssignedUserMustBeStaff);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var dueDate = command.DueDateUtc == default
            ? ServiceRequest.CalculateDefaultDueDate(now, command.Priority)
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
            return ServiceResult.NotFound(ErrorMessages.RequestNotFound);

        if (request.IsClosed)
            return ServiceResult.Failure(ErrorMessages.CannotModifyClosedRequest);

        if (string.IsNullOrWhiteSpace(command.Title))
            return ServiceResult.Failure(ErrorMessages.TitleRequired);

        if (string.IsNullOrWhiteSpace(command.Description))
            return ServiceResult.Failure(ErrorMessages.DescriptionRequired);

        if (!await _context.Rooms.AnyAsync(r => r.Id == command.RoomId, ct))
            return ServiceResult.NotFound(ErrorMessages.SelectedRoomNotFound);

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
            return ServiceResult.Conflict(ErrorMessages.ConcurrentUpdateConflict);
        }
    }

    public async Task<ServiceResult> AssignStaffAsync(
        int requestId,
        string staffUserId,
        CancellationToken ct = default)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(r => r.Id == requestId, ct);
        if (request is null)
            return ServiceResult.NotFound(ErrorMessages.RequestNotFound);

        if (request.IsClosed)
            return ServiceResult.Failure(ErrorMessages.CannotModifyClosedRequest);

        if (string.IsNullOrWhiteSpace(staffUserId))
            return ServiceResult.Failure(ErrorMessages.StaffRequired);

        if (!await _context.Users.AnyAsync(u => u.Id == staffUserId, ct))
            return ServiceResult.NotFound(ErrorMessages.SelectedStaffNotFound);

        if (!await IsStaffUserAsync(staffUserId, ct))
            return ServiceResult.Failure(ErrorMessages.AssignedUserMustBeStaff);

        request.AssignedStaffId = staffUserId;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict(ErrorMessages.ConcurrentUpdateConflict);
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
            return ServiceResult.NotFound(ErrorMessages.RequestNotFound);

        if (request.IsClosed)
            return ServiceResult.Failure(ErrorMessages.CannotModifyClosedRequest);

        if (request.AssignedStaffId is not null)
        {
            var message = request.AssignedStaffId == staffUserId
                ? ErrorMessages.AlreadyClaimedBySelf
                : ErrorMessages.AlreadyClaimedByOther;
            return ServiceResult.Conflict(message);
        }

        if (expectedRowVersion is { Length: > 0 })
            _context.SetOriginalRowVersion(request, expectedRowVersion);

        request.AssignedStaffId = staffUserId;

        try
        {
            await _context.SaveChangesAsync(ct);
            return ServiceResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict(ErrorMessages.ConcurrentClaimConflict);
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
            return ServiceResult.NotFound(ErrorMessages.RequestNotFound);

        if (!isAdmin)
        {
            if (request.AssignedStaffId is not null && request.AssignedStaffId != actorUserId)
                return ServiceResult.Forbidden(ErrorMessages.ForbiddenRequestStatusChange);

            if (request.AssignedStaffId is null)
                return ServiceResult.Failure(ErrorMessages.MustClaimBeforeStatusChange);
        }

        if (request.IsClosed)
            return ServiceResult.Failure(ErrorMessages.CannotModifyClosedRequest);

        if (request.Status == newStatus)
            return ServiceResult.Failure(ErrorMessages.RequestAlreadyInStatus);

        if (newStatus == RequestStatus.Cancelled && !isAdmin)
            return ServiceResult.Forbidden(ErrorMessages.OnlyAdminCanCancel);

        if (!request.CanTransitionTo(newStatus, isAdmin))
            return ServiceResult.Failure(ErrorMessages.InvalidStatusTransition);

        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote is { Length: > 500 })
            return ServiceResult.Failure(ErrorMessages.NoteTooLong);

        var oldStatus = request.Status;
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        request.Status = newStatus;

        if (newStatus == RequestStatus.Completed)
            request.CompletedAt = now;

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
            return ServiceResult.Conflict(ErrorMessages.ConcurrentUpdateConflict);
        }


    }
    private Task<bool> IsStaffUserAsync(string userId, CancellationToken ct)
    => _context.UserRoles.AnyAsync(
        ur => ur.UserId == userId &&
              _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Staff),
        ct);
}
