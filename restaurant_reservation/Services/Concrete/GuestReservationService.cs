using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Dto;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation_api.Messaging;
using restaurant_reservation_api.Models;
using System.Globalization;

namespace restaurant_reservation.Services.Concrete
{
    public class GuestReservationService : IGuestReservationService
    {
        private readonly IGuestReservationRepository _guestReservationRepository;
        private readonly ITableRepository _tableRepository;
        private readonly IUserReservationRepository _userReservationRepository;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;

        public GuestReservationService(
            IGuestReservationRepository guestReservationRepository,
            ITableRepository tableRepository,
            IUserReservationRepository userReservationRepository,
            IRabbitMQPublisher rabbitMQPublisher)
        {
            _guestReservationRepository = guestReservationRepository;
            _tableRepository = tableRepository;
            _userReservationRepository = userReservationRepository;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        public List<GuestReservation> GetAllGuestReservations()
        {
            var reservations = _guestReservationRepository.GuestReservations().ToList();

            foreach (var reservation in reservations)
            {
                if (IsOutdated(reservation) && !string.Equals(reservation.Status, ReservationStatus.Outdated.ToString()))
                {
                    reservation.Status = ReservationStatus.Outdated.ToString();
                    _guestReservationRepository.Update(reservation);
                }
            }

            return _guestReservationRepository.GuestReservations().ToList();
        }

        public GuestReservation? GetGuestReservationById(int id)
        {
            return _guestReservationRepository.GetById(id);
        }

        public async Task<(bool Success, string? ErrorMessage, GuestReservation? Reservation)> CreateGuestReservationAsync(GuestReservationDto dto)
        {
            var (error, startsAt) = ReservationRules.Validate(dto.ReservationDate, dto.ReservationHour, dto.NumberOfGuests);
            if (error != null)
            {
                return (false, error, null);
            }

            // Another request can take a table after this query, then the next one is tried.
            var guestReservation = ReservationRules.FindFreeTables(_tableRepository.Tables(), startsAt, dto.NumberOfGuests)
                .Select(table => new GuestReservation
                {
                    FullName = dto.FullName,
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    NumberOfGuests = dto.NumberOfGuests,
                    ReservationDate = startsAt,
                    TableId = table.Id,
                    Table = table,
                    CreatedAt = DateTime.UtcNow
                })
                .FirstOrDefault(_guestReservationRepository.TryAdd);

            if (guestReservation == null)
            {
                return (false, "No available tables for the requested date, time and number of guests.", null);
            }

            // RabbitMQ ile email bildirimi gönder
            var emailMessage = new EmailMessage
            {
                To = dto.Email,
                Subject = "Rezervasyonunuz Oluşturuldu!",
                Body = 
                    $"Sayın {dto.FullName},\n\n" +
                    $"Rezervasyonunuz başarıyla oluşturuldu!\n\n" +
                    $"Tarih: {startsAt:dd.MM.yyyy}\n" +
                    $"Saat: {startsAt:HH:mm}\n" +
                    $"Kişi Sayısı: {dto.NumberOfGuests}\n" +
                    $"Masa No: {guestReservation.TableId}\n\n" +
                    $"Bizi tercih ettiğiniz için teşekkür ederiz!"
            };
            await _rabbitMQPublisher.PublishEmailAsync(emailMessage);

            return (true, null, guestReservation);
        }

        public (bool Success, string? ErrorMessage) UpdateGuestReservation(int id, GuestReservation guestReservation)
        {
            var existingReservation = _guestReservationRepository.GetById(id);
            if (existingReservation == null)
            {
                throw new KeyNotFoundException($"Guest reservation with ID {id} not found.");
            }

            var (error, startsAt) = ReservationRules.Validate(
                guestReservation.ReservationDate,
                guestReservation.ReservationDate.ToString("HH:mm", CultureInfo.InvariantCulture),
                guestReservation.NumberOfGuests);
            if (error != null)
            {
                return (false, error);
            }

            var table = _tableRepository.GetById(guestReservation.TableId);
            if (table.Seats < guestReservation.NumberOfGuests)
            {
                return (false, "The table does not have enough seats.");
            }

            existingReservation.FullName = guestReservation.FullName;
            existingReservation.Email = guestReservation.Email;
            existingReservation.PhoneNumber = guestReservation.PhoneNumber;
            existingReservation.NumberOfGuests = guestReservation.NumberOfGuests;
            existingReservation.ReservationDate = startsAt;
            existingReservation.TableId = table.Id;
            existingReservation.Table = table;
            existingReservation.Status = ReservationStatus.Confirmed.ToString();

            return _guestReservationRepository.TryUpdate(existingReservation)
                ? (true, null)
                : (false, "The table is already reserved at that hour.");
        }

        public (bool Success, GuestReservation? Reservation) DeleteGuestReservation(int id)
        {
            var guestReservation = _guestReservationRepository.GetById(id);
            if (guestReservation == null)
            {
                return (false, null);
            }

            _guestReservationRepository.Delete(id);
            return (true, guestReservation);
        }

        public async Task<bool> ToggleReservationStatusAsync(int id)
        {
            var existingReservation = _guestReservationRepository.GetById(id);
            if (existingReservation == null)
            {
                return false;
            }

            if (existingReservation.Status == ReservationStatus.Confirmed.ToString())
            {
                existingReservation.Status = ReservationStatus.Pending.ToString();

                // Rezervasyon onayı iptal olduğunda email gönder
                var emailMessage = new EmailMessage
                {
                    To = existingReservation.Email,
                    Subject = "Rezervasyonunuz Onayınız İptal Edildi!",
                    Body =
                        $"Sayın {existingReservation.FullName},\n\n" +
                        $"Rezervasyonunuz yönetici tarafından onayınız iptal edildi.\n\n" +
                        $"Tarih: {existingReservation.ReservationDate:dd.MM.yyyy}\n" +
                        $"Saat: {existingReservation.ReservationDate:HH:mm}\n" +
                        $"Kişi Sayısı: {existingReservation.NumberOfGuests}\n" +
                        $"Masa No: {existingReservation.TableId}\n\n" +
                        $"Sorun olduğunu düşünüyorsanız bizimle iletişime geçebilirsiniz."
                };
                await _rabbitMQPublisher.PublishEmailAsync(emailMessage);
            }
            else if (existingReservation.Status == ReservationStatus.Pending.ToString())
            {
                existingReservation.Status = ReservationStatus.Confirmed.ToString();

                // Rezervasyon onaylandığında email gönder
                var emailMessage = new EmailMessage
                {
                    To = existingReservation.Email,
                    Subject = "Rezervasyonunuz Onaylandı!",
                    Body = 
                        $"Sayın {existingReservation.FullName},\n\n" +
                        $"Rezervasyonunuz yönetici tarafından onaylandı!\n\n" +
                        $"Tarih: {existingReservation.ReservationDate:dd.MM.yyyy}\n" +
                        $"Saat: {existingReservation.ReservationDate:HH:mm}\n" +
                        $"Kişi Sayısı: {existingReservation.NumberOfGuests}\n" +
                        $"Masa No: {existingReservation.TableId}\n\n" +
                        $"Sizi ağırlamak için sabırsızlanıyoruz!"
                };
                await _rabbitMQPublisher.PublishEmailAsync(emailMessage);
            }

            _guestReservationRepository.Update(existingReservation);
            return true;
        }

        public async Task<List<string>> GetAvailableHoursAsync(DateTime date)
        {
            date = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);

            var existingReservations = await _guestReservationRepository.GuestReservations()
                .Where(r => r.ReservationDate.Date == date.Date)
                .ToListAsync();

            var userReservations = await _userReservationRepository.UserReservations()
            .Where(r => r.ReservationDate.Date == date.Date)
                    .ToListAsync();

            foreach (var reservation in userReservations)
            {
                var guestReservation = new GuestReservation
                {
                    FullName = reservation.Customer?.FullName ?? "Made by Unknown User",
                    Email = reservation.Customer?.Email ?? "Made by Unknown User",
                    PhoneNumber = reservation.Customer?.PhoneNumber ?? "Made by Unknown User",
                    ReservationDate = reservation.ReservationDate,
                    TableId = reservation.TableId
                };
                existingReservations.Add(guestReservation);
            }

            var allTables = await _tableRepository.Tables()
                .Include(t => t.GuestReservations)
                .Include(t => t.UserReservations)
                .ToListAsync();

            var availableHours = WorkingHours.Hours.Where(hour =>
            {
                var timeSlot = DateTime.Parse(hour);

                var reservationsAtTime = existingReservations
                .Count(r => r.ReservationDate.Hour == timeSlot.Hour);

                return reservationsAtTime < allTables.Count;
            }).ToList();

            return availableHours;
        }

        private bool IsOutdated(GuestReservation reservation)
        {
            return reservation.ReservationDate < DateTime.UtcNow.ToLocalTime();
        }
    }
}
