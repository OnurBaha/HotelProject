using HotelProject.Application.Common;
using HotelProject.Application.Models;
using HotelProject.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Interfaces;

public interface IRequestService
{
    Task<ServiceResult<GuestRoomPortalDto>> GetGuestPortalByTokenAsync(string accessToken, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateGuestRequestAsync(CreateGuestRequestCommand command, CancellationToken ct = default);

    Task<PagedResult<RequestListItemDto>> GetPagedAsync(RequestFilter filter, string currentUserId, bool isAdmin, CancellationToken ct = default);
    Task<ServiceResult<RequestDetailDto>> GetDetailAsync(int requestId, string currentUserId, bool isAdmin, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAdminRequestAsync(CreateAdminRequestCommand command, string adminUserId, string adminDisplayName, CancellationToken ct = default);
    Task<ServiceResult> UpdateAdminRequestAsync(UpdateAdminRequestCommand command, CancellationToken ct = default);
    Task<ServiceResult> AssignStaffAsync(int requestId, string staffUserId, CancellationToken ct = default);

    Task<ServiceResult> ClaimAsync(int requestId, string staffUserId, byte[]? expectedRowVersion = null, CancellationToken ct = default);

    Task<ServiceResult> ChangeStatusAsync(
        int requestId,
        RequestStatus newStatus,
        string actorUserId,
        string actorDisplayName,
        bool isAdmin,
        string? note = null,
        CancellationToken ct = default);
}
