using restaurant_reservation.Models;

namespace restaurant_reservation.Data.Abstract
{
    public interface IGuestReservationRepository
    {
        /// <summary>Returns false when another reservation has the table at that hour.</summary>
        bool TryAdd(GuestReservation guestReservation);

        /// <inheritdoc cref="TryAdd"/>
        bool TryUpdate(GuestReservation guestReservation);

        void Update(GuestReservation guestReservation);
        void Delete(int id);
        GuestReservation GetById(int id);
        IQueryable<GuestReservation> GuestReservations();
    }
}
