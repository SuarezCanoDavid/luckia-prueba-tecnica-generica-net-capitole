# Build context: backend/
# Example: docker build -f src/Booking.Migrator/.Dockerfile -t booking-migrator ./backend

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first for better Docker layer caching
COPY ["src/Booking.Migrator/Booking.Migrator.csproj", "src/Booking.Migrator/"]
COPY ["src/Booking.Notifications.Worker/Booking.Notifications.Worker.csproj", "src/Booking.Notifications.Worker/"]
COPY ["src/Booking.Infrastructure/Booking.Infrastructure.csproj", "src/Booking.Infrastructure/"]
COPY ["src/Booking.Application/Booking.Application.csproj", "src/Booking.Application/"]
COPY ["src/Booking.Contracts/Booking.Contracts.csproj", "src/Booking.Contracts/"]
COPY ["src/Booking.Domain/Booking.Domain.csproj", "src/Booking.Domain/"]
RUN dotnet restore "src/Booking.Migrator/Booking.Migrator.csproj"

# Copy remaining source and publish
COPY src/ src/
WORKDIR "/src/src/Booking.Migrator"
RUN dotnet publish "Booking.Migrator.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Booking.Migrator.dll"]
