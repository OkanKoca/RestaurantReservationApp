using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Models;
using restaurant_reservation_api.Data;

namespace restaurant_reservation.Data.Concrete
{
    public class GuestReservationRepository : IGuestReservationRepository
    {
        private readonly RestaurantContext _restaurantContext;
        public GuestReservationRepository(RestaurantContext restaurantContext)
        {
            _restaurantContext = restaurantContext;
        }

        public bool TryAdd(GuestReservation guestReservation)
        {
            guestReservation.Slot = new ReservedSlot { TableId = guestReservation.TableId, StartsAt = guestReservation.ReservationDate };
            _restaurantContext.GuestReservations.Add(guestReservation);

            return _restaurantContext.TrySaveReservation();
        }

        public bool TryUpdate(GuestReservation guestReservation)
        {
            guestReservation.Slot ??= new ReservedSlot();
            guestReservation.Slot.TableId = guestReservation.TableId;
            guestReservation.Slot.StartsAt = guestReservation.ReservationDate;
            _restaurantContext.GuestReservations.Update(guestReservation);

            return _restaurantContext.TrySaveReservation();
        }

        public void Delete(int id)
        {
            _restaurantContext.GuestReservations.Remove(GetById(id));
            _restaurantContext.SaveChanges();
        }

        public IQueryable<GuestReservation> GuestReservations()
        {
            return _restaurantContext.GuestReservations.OrderBy(r => r.Id);
        }

        public GuestReservation GetById(int id)
        {
            var guestReservation = _restaurantContext.GuestReservations.Include(r => r.Slot).FirstOrDefault(t => t.Id == id);

            if (guestReservation == null)
            {
                throw new KeyNotFoundException($"GuestReservation with ID {id} not found.");
            }

            return guestReservation;
        }

        public void Update(GuestReservation guestReservation)
        {
            _restaurantContext.GuestReservations.Update(guestReservation);
            _restaurantContext.SaveChanges();
        }
    }
}
