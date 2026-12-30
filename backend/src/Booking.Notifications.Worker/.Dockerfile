# Build context: backend/
# Example: docker build -f src/Booking.Notifications.Worker/.Dockerfile -t booking-notifications-worker ./backend

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first for better Docker layer caching
COPY ["src/Booking.Notifications.Worker/Booking.Notifications.Worker.csproj", "src/Booking.Notifications.Worker/"]
COPY ["src/Booking.Contracts/Booking.Contracts.csproj", "src/Booking.Contracts/"]
RUN dotnet restore "src/Booking.Notifications.Worker/Booking.Notifications.Worker.csproj"

# Copy remaining source and publish
COPY src/ src/
WORKDIR "/src/src/Booking.Notifications.Worker"

# Pre-generate Wolverine handler code so no runtime Roslyn compiler is needed.
# A placeholder connection string satisfies the null check without connecting to PostgreSQL.
RUN DOTNET_ENVIRONMENT=Production \
    ConnectionStrings__BookingsDb="Host=localhost;Database=bookings;Username=bookings;Password=bookings" \
    dotnet run --no-restore --no-launch-profile -c $BUILD_CONFIGURATION -- codegen write

RUN dotnet publish "Booking.Notifications.Worker.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Booking.Notifications.Worker.dll"]
