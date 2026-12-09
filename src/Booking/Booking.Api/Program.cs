using Booking.Api.Endpoints;
using Booking.Api.Extensions;
using Booking.Application;
using Booking.Infrastructure;
using Booking.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<BookingDbContext>("booking-database");

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health/live", new()
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready");
app.MapBookingEndpoints();

app.MapGet("/", () => Results.Ok(new
{
    service = "Booking API",
    status = "Running"
}));

app.Run();

public partial class Program
{
}
