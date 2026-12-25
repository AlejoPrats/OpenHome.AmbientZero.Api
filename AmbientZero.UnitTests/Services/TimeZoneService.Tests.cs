using AmbientZero.Service.Services;

namespace AmbientZero.Service.Tests.Services;

public class TimeZoneServiceTests
{
    private readonly TimeZoneService _sut = new();

    [Fact]
    public void GetTimeFromTimezone_ShouldReturnOriginalDate_WhenTimezoneIsEmpty()
    {
        // Arrange
        var date = new DateTime(2026, 10, 15, 12, 30, 0, DateTimeKind.Utc);

        // Act
        var result = _sut.GetTimeFromTimezone(date, string.Empty);

        // Assert
        Assert.Equal(date, result);
    }

    [Fact]
    public void GetTimeFromTimezone_StringOverload_ShouldReturnNull_WhenDateIsNull()
    {
        // Act
        var result = _sut.GetTimeFromTimezone(null, "UTC");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetTimeFromTimezone_StringOverload_ShouldReturnNull_WhenDateIsInvalid()
    {
        // Act
        var result = _sut.GetTimeFromTimezone("not a date", "UTC");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetTimeFromTimezone_StringOverload_ShouldParseValidDate()
    {
        // Arrange
        var input = "2026-10-15 12:00:00";

        // Act
        var result = _sut.GetTimeFromTimezone(input, string.Empty);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(
            new DateTime(2026, 10, 15, 12, 0, 0),
            result!.Value);
    }

    [Fact]
    public void GetSartTimezone_ShouldReturnMidnightForUtcTimezone()
    {
        // Arrange
        var date = new DateTime(
            2026,
            10,
            15,
            18,
            37,
            42);

        // Act
        var result = _sut.GetSartTimezone(date, "UTC");

        // Assert
        Assert.Equal(
            new DateTime(
                2026,
                10,
                15,
                0,
                0,
                0,
                DateTimeKind.Utc),
            result.DayStart);
    }

    [Fact]
    public void GetSartTimezone_ShouldIgnoreTimePortion()
    {
        // Arrange
        var morning = new DateTime(2026, 10, 15, 8, 0, 0);
        var evening = new DateTime(2026, 10, 15, 20, 0, 0);

        // Act
        var morningResult = _sut.GetSartTimezone(morning, "UTC");
        var eveningResult = _sut.GetSartTimezone(evening, "UTC");

        // Assert
        Assert.Equal(
            morningResult.DayStart,
            eveningResult.DayStart);
    }

    [Fact]
    public void GetSartTimezone_ShouldReturnStartOfRequestedDay()
    {
        // Arrange
        var date = new DateTime(
            2026,
            10,
            15,
            23,
            59,
            59);

        // Act
        var result = _sut.GetSartTimezone(date, "UTC");

        // Assert
        Assert.Equal(15, result.DayStart.Day);
        Assert.Equal(0, result.DayStart.Hour);
        Assert.Equal(0, result.DayStart.Minute);
        Assert.Equal(0, result.DayStart.Second);
    }
}
