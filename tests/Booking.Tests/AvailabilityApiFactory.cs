using Availability.Api;
using Availability.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Booking.Tests;

internal sealed class AvailabilityApiFactory : WebApplicationFactory<AvailabilityApiMarker>
{
    private readonly string _databaseName = $"availability-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AvailabilityDatabase"] = "Host=localhost;Database=availability_tests"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AvailabilityDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AvailabilityDbContext>>();
            services.RemoveAll<AvailabilityDbContext>();
            services.AddDbContext<AvailabilityDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
