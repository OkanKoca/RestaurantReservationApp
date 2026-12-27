using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Dto;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation_api.Dto;
using restaurant_reservation_api.Messaging;

namespace restaurant_reservation.Services.Concrete
{
    public class UserReservationService : IUserReservationService
    {
        private readonly IUserReservationRepository _userReservationRepository;
        private readonly ITableRepository _tableRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IMapper _mapper;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;

        public UserReservationService(
            IUserReservationRepository userReservationRepository,
            ITableRepository tableRepository,
            UserManager<AppUser> userManager,
            IMapper mapper,
            IRabbitMQPublisher rabbitMQPublisher)
        {
            _userReservationRepository = userReservationRepository;
            _tableRepository = tableRepository;
            _userManager = userManager;
            _mapper = mapper;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        public List<AdminUserReservationDto> GetAllUserReservations()
        {
            var userReservations = new List<AdminUserReservationDto>();

            foreach (var reservation in _userReservationRepository.UserReservations().ToList())
            {
                if (reservation.Customer == null)
                {
                    continue;
                }

                if (IsOutdated(reservation))
                {
                    reservation.Status = ReservationStatus.Outdated.ToString();
                    _userReservationRepository.Update(reservation);
                }

                var reservationDto = _mapper.Map<AdminUserReservationDto>(reservation);
                userReservations.Add(reservationDto);
            }

            return userReservations;
        }

        public UserReservation? GetUserReservationById(int id)
        {
            return _userReservationRepository.GetById(id);
        }

        public async Task<(bool Success, string? ErrorMessage, UserReservation? Reservation)> CreateUserReservationAsync(int customerId, UserReservationDto dto)
        {
            var (error, startsAt) = ReservationRules.Validate(dto.ReservationDate, dto.ReservationHour, dto.NumberOfGuests);
            if (error != null)
            {
                return (false, error, null);
            }

            var table = ReservationRules.FindSmallestFreeTable(_tableRepository.Tables(), startsAt, dto.NumberOfGuests);
            if (table == null)
            {
                return (false, "No available tables for the requested date, time and number of guests.", null);
            }

            var customer = await _userManager.FindByIdAsync(customerId.ToString())
                ?? throw new KeyNotFoundException($"User with ID {customerId} not found.");

            var userReservation = new UserReservation
            {
                Customer = customer,
                NumberOfGuests = dto.NumberOfGuests,
                ReservationDate = startsAt,
                TableId = table.Id,
                Table = table,
                CreatedAt = DateTime.UtcNow,
            };

            _userReservationRepository.Add(userReservation);

            // RabbitMQ ile email bildirimi gönder
            if (customer.Email != null)
            {
                var emailMessage = new EmailMessage
                {
                    To = customer.Email,
                    Subject = "Rezervasyonunuz Oluþturuldu!",
                    Body = $"Sayýn {customer.FullName},\n\n" +
                           $"Rezervasyonunuz baþarýyla oluþturuldu!\n\n" +
                           $"Tarih: {startsAt:dd.MM.yyyy}\n" +
                           $"Saat: {startsAt:HH:mm}\n" +
                           $"Kiþi Sayýsý: {dto.NumberOfGuests}\n" +
                           $"Masa No: {table.Id}\n\n" +
                           $"Bizi tercih ettiðiniz için teþekkür ederiz!"
                };
                await _rabbitMQPublisher.PublishEmailAsync(emailMessage);
            }

            return (true, null, userReservation);
        }

        public void UpdateUserReservation(int id, UserReservationDto dto)
        {
            var existingReservation = _userReservationRepository.GetById(id);
            if (existingReservation == null)
            {
                throw new KeyNotFoundException($"User reservation with ID {id} not found.");
            }

            existingReservation.NumberOfGuests = dto.NumberOfGuests;
            existingReservation.ReservationDate = dto.ReservationDate;
            existingReservation.ReservationDate = new DateTime(
                existingReservation.ReservationDate.Year,
                existingReservation.ReservationDate.Month,
                existingReservation.ReservationDate.Day,
                int.Parse(dto.ReservationHour!.Split(':')[0]), 0, 0);
            existingReservation.Status = dto.Status;

            existingReservation.Table!.UserReservations.Remove(existingReservation);
            existingReservation.Table.UserReservations.Add(existingReservation);

            _userReservationRepository.Update(existingReservation);
        }

        public async Task<bool> ToggleReservationStatusAsync(int id)
        {
            var existingReservation = _userReservationRepository.GetById(id);
            if (existingReservation == null)
            {
                return false;
            }

            if (existingReservation.Status == ReservationStatus.Confirmed.ToString())
            {
                existingReservation.Status = ReservationStatus.Pending.ToString();

                if (existingReservation.Customer?.Email != null)
                {
                    var emailMessage = new EmailMessage
                    {
                        To = existingReservation.Customer.Email,
                        Subject = "Rezervasyonunuz Onayýnýz Ýptal Edildi!",
                        Body = $"Sayýn {existingReservation.Customer.FullName},\n\n" +
                               $"Rezervasyonunuz yönetici tarafýndan onayýnýz iptal edildi.\n\n" +
                               $"Tarih: {existingReservation.ReservationDate:dd.MM.yyyy}\n" +
                               $"Saat: {existingReservation.ReservationDate:HH:mm}\n" +
                               $"Kiþi Sayýsý: {existingReservation.NumberOfGuests}\n" +
                               $"Masa No: {existingReservation.TableId}\n\n" +
                               $"Sorun olduðunu düþünüyorsanýz bizimle iletiþime geçebilirsiniz."
                    };
                    await _rabbitMQPublisher.PublishEmailAsync(emailMessage);
                }
            }
            else if (existingReservation.Status == ReservationStatus.Pending.ToString())
            {
                existingReservation.Status = ReservationStatus.Confirmed.ToString();

                // Rezervasyon onaylandýðýnda email gönder
                if (existingReservation.Customer?.Email != null)
                {
                    var emailMessage = new EmailMessage
                    {
                        To = existingReservation.Customer.Email,
                        Subject = "Rezervasyonunuz Onaylandý!",
                        Body = $"Sayýn {existingReservation.Customer.FullName},\n\n" +
                               $"Rezervasyonunuz yönetici tarafýndan onaylandý!\n\n" +
                               $"Tarih: {existingReservation.ReservationDate:dd.MM.yyyy}\n" +
                               $"Saat: {existingReservation.ReservationDate:HH:mm}\n" +
                               $"Kiþi Sayýsý: {existingReservation.NumberOfGuests}\n" +
                               $"Masa No: {existingReservation.TableId}\n\n" +
                               $"Sizi aðýrlamak için sabýrsýzlanýyoruz!"
                    };
                    await _rabbitMQPublisher.PublishEmailAsync(emailMessage);
                }
            }

            _userReservationRepository.Update(existingReservation);
            return true;
        }

        public async Task<List<UserReservationDto>> GetUserReservationsAsync(int userId)
        {
            var reservationsDb = await _userReservationRepository.UserReservations()
                .Where(r => r.Customer!.Id == userId)
                .Include(r => r.Table)
                .ToListAsync();

            return _mapper.Map<List<UserReservationDto>>(reservationsDb);
        }

        public async Task<(bool Success, UserReservation? Reservation)> CancelUserReservationAsync(int reservationId, int userId)
        {
            var reservationToCancel = await _userReservationRepository.UserReservations()
                .Where(r => r.Customer!.Id == userId)
                .Include(r => r.Table)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservationToCancel == null)
            {
                return (false, null);
            }

            _userReservationRepository.Delete(reservationId);
            return (true, reservationToCancel);
        }

        public (bool Success, UserReservation? Reservation) DeleteUserReservation(int id)
        {
            var userReservation = _userReservationRepository.GetById(id);
            if (userReservation == null)
            {
                return (false, null);
            }

            _userReservationRepository.Delete(id);
            return (true, userReservation);
        }

        private bool IsOutdated(UserReservation reservation)
        {
            return reservation.ReservationDate < DateTime.UtcNow.ToLocalTime();
        }
    }
}
