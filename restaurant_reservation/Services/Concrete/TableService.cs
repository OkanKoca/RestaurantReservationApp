using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Dto;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation_api.Dto;
using restaurant_reservation_api.Mapping;
using restaurant_reservation_api.Models;

namespace restaurant_reservation.Services.Concrete
{
    public class TableService : ITableService
    {
        private readonly ITableRepository _tableRepository;

        public TableService(ITableRepository tableRepository)
        {
            _tableRepository = tableRepository;
        }

        public List<TableDto> GetAllTables()
        {
            return _tableRepository.Tables().AsEnumerable().Select(table => table.ToDto()).ToList();
        }

        public Table? GetTableById(int id)
        {
            return _tableRepository.GetById(id);
        }

        public List<UserReservationDto> GetTableUserReservations(int id, DateTime? dateTime)
        {
            var table = _tableRepository.GetById(id);
            if (table == null)
            {
                return new List<UserReservationDto>();
            }

            var query = table.UserReservations.AsQueryable();
            if (dateTime.HasValue)
            {
                var d = dateTime.Value.Date;
                query = query.Where(r => r.ReservationDate.Date == d);
            }

            return query.Select(reservation => reservation.ToDto()).ToList();
        }

        public List<AdminGuestReservationTableDto> GetTableGuestReservations(int id, DateTime? dateTime)
        {
            var table = _tableRepository.GetById(id);
            if (table == null)
            {
                return new List<AdminGuestReservationTableDto>();
            }

            var query = table.GuestReservations.AsQueryable();
            if (dateTime.HasValue)
            {
                var d = dateTime.Value.Date;
                query = query.Where(g => g.ReservationDate.Date == d);
            }

            return query.Select(reservation => reservation.ToAdminDto()).ToList();
        }

        public double GetTableOccupancy(int id, DateTime dateTime)
        {
            var table = _tableRepository.GetById(id);
            if (table == null)
            {
                return 0;
            }

            var countOfWorkingHours = WorkingHours.Hours.Length;

            var userReservations = table.UserReservations
                      .Where(u => u.ReservationDate.Date == dateTime.Date)
                   .ToList();
            var guestReservations = table.GuestReservations
               .Where(g => g.ReservationDate.Date == dateTime.Date)
                        .ToList();

            int countOfReservationsAtDate = userReservations.Count + guestReservations.Count;

            return ((double)countOfReservationsAtDate / countOfWorkingHours) * 100;
        }

        public Table CreateTable(TableDto tableDto)
        {
            var table = new Table();
            tableDto.CopyTo(table);
            _tableRepository.Add(table);
            return table;
        }

        public void UpdateTable(int id, TableDto tableDto)
        {
            var table = _tableRepository.GetById(id);
            if (table == null)
            {
                throw new KeyNotFoundException($"Table with ID {id} not found.");
            }

            tableDto.CopyTo(table);
            _tableRepository.Update(table);
        }

        public bool DeleteTable(int id)
        {
            if (_tableRepository.GetById(id) == null)
            {
                return false;
            }

            _tableRepository.Delete(id);
            return true;
        }
    }
}
