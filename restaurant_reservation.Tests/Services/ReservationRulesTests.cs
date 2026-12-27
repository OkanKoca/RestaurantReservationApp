using restaurant_reservation.Models;
using restaurant_reservation.Services.Concrete;

namespace restaurant_reservation.Tests.Services;

public class ReservationRulesTests
{
    private static readonly DateTime Tomorrow = DateTime.Today.AddDays(1);

    [Theory]
    [InlineData(1, "19:00", 0)]
    [InlineData(1, "19:00", -3)]
    [InlineData(1, "03:00", 2)]
    [InlineData(1, "abc", 2)]
    [InlineData(1, null, 2)]
    [InlineData(-1, "19:00", 2)]
    public void Validate_InvalidRequest_ReturnsError(int daysFromToday, string? hour, int numberOfGuests)
    {
        var (error, _) = ReservationRules.Validate(DateTime.Today.AddDays(daysFromToday), hour, numberOfGuests);

        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_ValidRequest_ReturnsStartTime()
    {
        var (error, startsAt) = ReservationRules.Validate(Tomorrow, "19:00", 2);

        Assert.Null(error);
        Assert.Equal(Tomorrow.AddHours(19), startsAt);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(5, 1)]
    [InlineData(7, null)]
    public void FindFreeTables_ReturnsSmallestTableThatFitsFirst(int numberOfGuests, int? expectedTableId)
    {
        var tables = new List<Table>
        {
            new() { Id = 1, Seats = 6 },
            new() { Id = 2, Seats = 2 },
            new() { Id = 3, Seats = 4 }
        }.AsQueryable();

        var freeTables = ReservationRules.FindFreeTables(tables, Tomorrow.AddHours(19), numberOfGuests);

        Assert.Equal(expectedTableId, freeTables.FirstOrDefault()?.Id);
    }

    [Fact]
    public void FindFreeTables_SkipsTablesReservedAtThatHour()
    {
        var startsAt = Tomorrow.AddHours(19);
        var tables = new List<Table>
        {
            new() { Id = 1, Seats = 2, ReservedSlots = [new() { StartsAt = startsAt }] },
            new() { Id = 2, Seats = 2, ReservedSlots = [new() { StartsAt = startsAt.AddHours(1) }] },
            new() { Id = 3, Seats = 4 }
        }.AsQueryable();

        Assert.Equal([2, 3], ReservationRules.FindFreeTables(tables, startsAt, 2).Select(t => t.Id));
    }
}
