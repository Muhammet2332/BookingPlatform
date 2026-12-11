using Availability.Application.Interfaces;
using Availability.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Availability.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAvailabilityApplication(
        this IServiceCollection services)
    {
        services.AddScoped<IReservationService, ReservationService>();
        return services;
    }
}
