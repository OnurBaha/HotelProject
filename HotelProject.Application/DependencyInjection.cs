using HotelProject.Application.Interfaces;
using HotelProject.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HotelProject.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IAccessTokenGenerator, CryptoAccessTokenGenerator>();

        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IGuestRequestService, GuestRequestService>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}