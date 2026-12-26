using HotelProject.Application.Common;
using HotelProject.Application.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Interfaces;

public interface IRoomService
{
    Task<List<RoomDto>> GetAllAsync(CancellationToken ct = default);
    Task<RoomDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<RoomDto>> CreateAsync(CreateRoomCommand command, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(UpdateRoomCommand command, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}
