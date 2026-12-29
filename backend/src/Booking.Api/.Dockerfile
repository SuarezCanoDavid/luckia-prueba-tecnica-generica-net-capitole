# Build context: backend/
# Example: docker build -f src/Booking.Api/.Dockerfile -t booking-api ./backend

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files first for better Docker layer caching
COPY ["src/Booking.Api/Booking.Api.csproj", "src/Booking.Api/"]
COPY ["src/Booking.Application/Booking.Application.csproj", "src/Booking.Application/"]
COPY ["src/Booking.Contracts/Booking.Contracts.csproj", "src/Booking.Contracts/"]
COPY ["src/Booking.Domain/Booking.Domain.csproj", "src/Booking.Domain/"]
COPY ["src/Booking.Infrastructure/Booking.Infrastructure.csproj", "src/Booking.Infrastructure/"]
RUN dotnet restore "src/Booking.Api/Booking.Api.csproj"

# Copy remaining source and publish
COPY src/ src/
WORKDIR "/src/src/Booking.Api"

# Pre-generate Wolverine handler code so it is compiled into Booking.Api.dll.
# A placeholder connection string satisfies AddInfrastructure's null check without connecting to PostgreSQL.
RUN ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__BookingsDb="Host=localhost;Database=bookings;Username=bookings;Password=bookings" \
    dotnet run --no-restore --no-launch-profile -c $BUILD_CONFIGURATION -- codegen write

RUN dotnet publish "Booking.Api.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Booking.Api.dll"]
