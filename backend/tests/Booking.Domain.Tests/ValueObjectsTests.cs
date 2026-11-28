using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Tests;

public class ValueObjectsTests
{
    [Fact]
    public void BookingId_CreateWithEmptyGuid_Fails()
    {
        var result = BookingId.Create(Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidBookingId, result.Error);
    }

    [Fact]
    public void BookingId_ValueEquality_Works()
    {
        var guid = Guid.NewGuid();
        var id1 = BookingId.Create(guid).Value;
        var id2 = BookingId.Create(guid).Value;

        Assert.Equal(id1, id2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResourceId_CreateWithBlank_Fails(string? value)
    {
        var result = ResourceId.Create(value);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidResourceId, result.Error);
    }

    [Fact]
    public void ResourceId_TrimsWhitespace_AndSupportsValueEquality()
    {
        var r1 = ResourceId.Create("  Room-A  ").Value;
        var r2 = ResourceId.Create("Room-A").Value;

        Assert.Equal("Room-A", r1.Value);
        Assert.Equal(r1, r2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("user@localhost")]
    [InlineData("user name@example.com")]
    public void Email_CreateWithInvalidFormat_Fails(string? rawEmail)
    {
        var result = Email.Create(rawEmail);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidEmail, result.Error);
    }

    [Fact]
    public void Email_NormalizesToLowercaseAndTrimmed()
    {
        var email = Email.Create("  Alice@Example.COM  ").Value;

        Assert.Equal("alice@example.com", email.Value);
    }

    [Fact]
    public void Customer_NameBoundary_Accepts100CharsAndRejects101Chars()
    {
        var name100 = new string('A', 100);
        var name101 = new string('A', 101);

        var okResult = Customer.Create(name100, "alice@example.com");
        var failResult = Customer.Create(name101, "alice@example.com");

        Assert.True(okResult.IsSuccess);
        Assert.Equal(name100, okResult.Value.Name);

        Assert.True(failResult.IsFailure);
        Assert.Equal(BookingErrors.InvalidCustomerName, failResult.Error);
    }
}
