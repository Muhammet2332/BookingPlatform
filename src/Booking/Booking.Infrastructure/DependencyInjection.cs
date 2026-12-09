
using Booking.Application.Interfaces;
using Booking.Infrastructure.Clients;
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

        var catalogBaseAddress = GetServiceBaseAddress(configuration, "Catalog");
        var availabilityBaseAddress = GetServiceBaseAddress(configuration, "Availability");

        services.AddDbContext<BookingDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IBookingDbContext>(provider =>
            provider.GetRequiredService<BookingDbContext>());

        services.AddHttpClient<ICatalogRoomClient, CatalogRoomHttpClient>(client =>
        {
            client.BaseAddress = catalogBaseAddress;
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHttpClient<IRoomAvailabilityClient, RoomAvailabilityHttpClient>(client =>
        {
            client.BaseAddress = availabilityBaseAddress;
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }

    private static Uri GetServiceBaseAddress(
        IConfiguration configuration,
        string serviceName)
    {
        var value = configuration[$"Services:{serviceName}:BaseUrl"];

        if (!Uri.TryCreate(value, UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                $"A valid HTTP base URL must be configured for {serviceName}.");
        }

        return address;
    }
}
