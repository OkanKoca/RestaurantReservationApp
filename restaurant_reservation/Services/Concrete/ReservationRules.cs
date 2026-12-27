using restaurant_reservation.Models;
using restaurant_reservation_api.Models;

namespace restaurant_reservation.Services.Concrete
{
    public static class ReservationRules
    {
        public static (string? Error, DateTime StartsAt) Validate(DateTime date, string? hour, int numberOfGuests)
        {
            if (numberOfGuests < 1)
            {
                return ("Number of guests must be at least 1.", default);
            }

            if (!WorkingHours.Hours.Contains(hour))
            {
                return ("Reservation hour must be within working hours.", default);
            }

            var startsAt = DateTime.SpecifyKind(date.Date.Add(TimeSpan.Parse(hour!)), DateTimeKind.Unspecified);

            return startsAt <= DateTime.Now
                ? ("Reservation date can't be in the past.", default)
                : (null, startsAt);
        }

        public static List<Table> FindFreeTables(IQueryable<Table> tables, DateTime startsAt, int numberOfGuests)
        {
            return tables
                .Where(table => table.Seats >= numberOfGuests &&
                    !table.ReservedSlots.Any(slot => slot.StartsAt == startsAt))
                .OrderBy(table => table.Seats)
                .ThenBy(table => table.Id)
                .ToList();
        }
    }
}
