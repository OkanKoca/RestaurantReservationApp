using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation_api.Data;

namespace restaurant_reservation.Data.Concrete
{
    public class UserReservationRepository : IUserReservationRepository
    {
        private readonly RestaurantContext _restaurantContext;
        public UserReservationRepository(RestaurantContext restaurantContext)
        {
            _restaurantContext = restaurantContext;
        }

        public bool TryAdd(UserReservation userReservation)
        {
            userReservation.Slot = new ReservedSlot { TableId = userReservation.TableId, StartsAt = userReservation.ReservationDate };
            _restaurantContext.Reservations.Add(userReservation);

            return _restaurantContext.TrySaveReservation();
        }

        public bool TryUpdate(UserReservation userReservation)
        {
            userReservation.Slot ??= new ReservedSlot();
            userReservation.Slot.TableId = userReservation.TableId;
            userReservation.Slot.StartsAt = userReservation.ReservationDate;
            _restaurantContext.Reservations.Update(userReservation);

            return _restaurantContext.TrySaveReservation();
        }

        public void Delete(int id)
        {
            _restaurantContext.Reservations.Remove(GetById(id));
            _restaurantContext.SaveChanges();
        }

        public IQueryable<UserReservation> UserReservations()
        {
            return _restaurantContext.Reservations.Include(r => r.Customer).OrderBy(r => r.Id);
        }

        public UserReservation GetById(int id)
        {
            var userReservation = _restaurantContext.Reservations.Include(c => c.Customer).Include(t=> t.Table).Include(r => r.Slot).FirstOrDefault(t => t.Id == id);

            if (userReservation == null)
            {
                throw new KeyNotFoundException($"UserReservation with ID {id} not found.");
            }

            return userReservation;
        }

        public void Update(UserReservation userReservation)
        {
            _restaurantContext.Reservations.Update(userReservation);
            _restaurantContext.SaveChanges();
        }
    }
}
