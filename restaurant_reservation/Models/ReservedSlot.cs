namespace restaurant_reservation.Models
{
    /// <summary>One table for one hour. Its unique index is what stops two reservations from sharing a table.</summary>
    public class ReservedSlot
    {
        public int Id { get; set; }
        public int TableId { get; set; }
        public DateTime StartsAt { get; set; }
        public int? UserReservationId { get; set; }
        public int? GuestReservationId { get; set; }
    }
}
