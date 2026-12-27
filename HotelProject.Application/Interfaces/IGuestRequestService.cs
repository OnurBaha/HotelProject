using HotelProject.Application.Common;
using HotelProject.Application.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Interfaces;

public interface IGuestRequestService
{
    Task<ServiceResult<GuestRoomPortalDto>> GetPortalByTokenAsync(string accessToken, CancellationToken ct = default);
    Task<ServiceResult<int>> CreateRequestAsync(CreateGuestRequestCommand command, CancellationToken ct = default);
}
