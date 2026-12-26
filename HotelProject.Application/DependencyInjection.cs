using HotelProject.Application.Interfaces;
using HotelProject.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HotelProject.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IRequestService, RequestService>();
        return services;
    }
}