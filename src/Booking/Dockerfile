
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project files first to cache NuGet restore
COPY ["src/Booking/Booking.Api/Booking.Api.csproj", "src/Booking/Booking.Api/"]
COPY ["src/Booking/Booking.Application/Booking.Application.csproj", "src/Booking/Booking.Application/"]
COPY ["src/Booking/Booking.Domain/Booking.Domain.csproj", "src/Booking/Booking.Domain/"]
COPY ["src/Booking/Booking.Infrastructure/Booking.Infrastructure.csproj", "src/Booking/Booking.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "src/Booking/Booking.Api/Booking.Api.csproj"

# Copy source code
COPY src/Booking/ src/Booking/

# Publish application
WORKDIR /src/src/Booking/Booking.Api

RUN dotnet publish "Booking.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

USER root

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "Booking.Api.dll"]
