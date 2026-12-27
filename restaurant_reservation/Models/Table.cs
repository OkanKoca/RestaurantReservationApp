using System.Text.Json.Serialization;

namespace restaurant_reservation.Models
{
    public class Table
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public int Seats { get; set; }
        public bool IsReserved { get; set; } = false;
        public List<UserReservation>? UserReservations { get; set; }  = new List<UserReservation>(); 
        public List<GuestReservation>? GuestReservations { get; set; }  = new List<GuestReservation>();

        [JsonIgnore]
        public List<ReservedSlot> ReservedSlots { get; set; } = new List<ReservedSlot>();

        public DateTime? ReservedUntil { get; set; } //no need
    }
}
