using Availability.Application.Interfaces;
using Availability.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Availability.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAvailabilityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AvailabilityDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("AvailabilityDatabase")
                ?? throw new InvalidOperationException(
                    "Connection string 'AvailabilityDatabase' was not found.");

            options.UseNpgsql(connectionString);
        });
        services.AddScoped<IReservationRepository, ReservationRepository>();

        return services;
    }
}
