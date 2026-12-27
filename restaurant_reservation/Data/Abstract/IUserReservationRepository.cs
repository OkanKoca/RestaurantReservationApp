using restaurant_reservation.Models;

namespace restaurant_reservation.Data.Abstract
{
    public interface IUserReservationRepository
    {
        /// <summary>Returns false when another reservation has the table at that hour.</summary>
        bool TryAdd(UserReservation userReservation);

        /// <inheritdoc cref="TryAdd"/>
        bool TryUpdate(UserReservation userReservation);

        void Update(UserReservation userReservation);
        void Delete(int id);
        UserReservation GetById(int id);
        IQueryable<UserReservation> UserReservations();
    }
}
