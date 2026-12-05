
using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Booking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("BookingDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'BookingDatabase' was not found.");

        services.AddDbContext<BookingDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IBookingDbContext>(provider =>
            provider.GetRequiredService<BookingDbContext>());

        return services;
    }
}
