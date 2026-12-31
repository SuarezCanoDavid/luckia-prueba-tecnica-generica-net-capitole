using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Booking.Application.Bookings.Dtos;

namespace Booking.Api.IntegrationTests;

public sealed class ConfirmBookingIntegrationTests(BookingApiFactory factory) : IClassFixture<BookingApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public async Task ConfirmBooking_PublishesBookingConfirmedV1Event()
    {
        var client = factory.CreateClient();
        var resourceId = $"Room-{Guid.NewGuid():N}";
        var start = DateTimeOffset.UtcNow.AddDays(2);
        var end = start.AddHours(1);
        var correlationId = Guid.NewGuid().ToString("D");

        var (createdStatus, created) = await CreateBookingAsync(client, resourceId, "Ana García", "ana@example.com", start, end);

        Assert.Equal(HttpStatusCode.Created, createdStatus);
        Assert.NotNull(created);

        var (confirmStatus, confirmed, _) = await ConfirmBookingAsync(client, created.Id, correlationId);

        Assert.Equal(HttpStatusCode.OK, confirmStatus);
        Assert.NotNull(confirmed);
        Assert.Equal("Confirmed", confirmed.Status);

        var publishedEvent = await factory.WaitForBookingConfirmedEventAsync(created.Id, TimeSpan.FromSeconds(15));

        Assert.NotNull(publishedEvent);
        Assert.Equal(created.Id, publishedEvent.BookingId);
        Assert.Equal(resourceId, publishedEvent.ResourceId);
        Assert.Equal("ana@example.com", publishedEvent.CustomerEmail);
        Assert.Equal(correlationId, publishedEvent.CorrelationId);
    }

    [Fact]
    public async Task ConfirmBooking_WhenOverlappingConfirmedExists_Returns409Conflict()
    {
        var client = factory.CreateClient();
        var resourceId = $"Room-{Guid.NewGuid():N}";
        var start = DateTimeOffset.UtcNow.AddDays(3);
        var end = start.AddHours(2);

        var (firstStatus, first) = await CreateBookingAsync(client, resourceId, "User One", "one@example.com", start, end);
        var (secondStatus, second) = await CreateBookingAsync(client, resourceId, "User Two", "two@example.com", start.AddMinutes(30), end.AddMinutes(30));

        Assert.Equal(HttpStatusCode.Created, firstStatus);
        Assert.NotNull(first);
        Assert.Equal(HttpStatusCode.Created, secondStatus);
        Assert.NotNull(second);

        var (firstConfirmStatus, _, _) = await ConfirmBookingAsync(client, first.Id);

        Assert.Equal(HttpStatusCode.OK, firstConfirmStatus);

        var (secondConfirmStatus, _, errorCode) = await ConfirmBookingAsync(client, second.Id);

        Assert.Equal(HttpStatusCode.Conflict, secondConfirmStatus);
        Assert.Equal("booking.overlap", errorCode);
    }

    [Fact]
    public async Task ConfirmBooking_ConcurrentOverlappingRequests_OnlyOneSucceeds()
    {
        var client = factory.CreateClient();
        var resourceId = $"Room-{Guid.NewGuid():N}";
        var start = DateTimeOffset.UtcNow.AddDays(4);
        var end = start.AddHours(2);

        var (firstStatus, first) = await CreateBookingAsync(client, resourceId, "User A", "a@example.com", start, end);
        var (secondStatus, second) = await CreateBookingAsync(client, resourceId, "User B", "b@example.com", start.AddMinutes(30), end.AddMinutes(30));

        Assert.Equal(HttpStatusCode.Created, firstStatus);
        Assert.NotNull(first);
        Assert.Equal(HttpStatusCode.Created, secondStatus);
        Assert.NotNull(second);

        var confirmFirst = ConfirmBookingAsync(client, first.Id);
        var confirmSecond = ConfirmBookingAsync(client, second.Id);
        var results = await Task.WhenAll(confirmFirst, confirmSecond);
        var statuses = results.Select(result => result.StatusCode).ToList();

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Single(statuses, status => status == HttpStatusCode.Conflict);
    }

    private static async Task<(HttpStatusCode StatusCode, BookingDto? Booking, string? ErrorCode)> ConfirmBookingAsync(HttpClient client, Guid bookingId, string? correlationId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/bookings/{bookingId}/confirm");

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.Add("X-Correlation-Id", correlationId);
        }

        using var response = await client.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.OK)
        {
            var booking = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);

            return (response.StatusCode, booking, null);
        }

        var problemJson = await response.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(problemJson))
        {
            return (response.StatusCode, null, null);
        }

        using var doc = JsonDocument.Parse(problemJson);
        var hasCode = doc.RootElement.TryGetProperty("code", out var codeElement);
        var errorCode = hasCode ? codeElement.GetString() : null;

        return (response.StatusCode, null, errorCode);
    }

    private static async Task<(HttpStatusCode StatusCode, BookingDto? Booking)> CreateBookingAsync(HttpClient client, string resourceId, string customerName, string customerEmail, DateTimeOffset start, DateTimeOffset end)
    {
        var payload = new
        {
            resourceId,
            customer = new
            {
                name = customerName,
                email = customerEmail
            },
            start,
            end
        };

        using var response = await client.PostAsJsonAsync("/api/bookings", payload);

        if (response.StatusCode != HttpStatusCode.Created)
        {
            return (response.StatusCode, null);
        }

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>(JsonOptions);

        return (response.StatusCode, booking);
    }
}
