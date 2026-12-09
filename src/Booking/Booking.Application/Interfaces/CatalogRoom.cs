namespace Booking.Application.Interfaces;

public sealed record CatalogRoom(
    int Id,
    decimal BasePricePerNight,
    string Status);
