using restaurant_reservation_system.Models.Dto;
using restaurant_reservation_system.Models.ViewModel;
using Riok.Mapperly.Abstractions;

namespace restaurant_reservation_system.Mapping
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
    public static partial class ViewModelMappings
    {
        public static partial UserReservationViewModel ToViewModel(this AdminUserReservationDto reservation);

        public static partial AdminGuestReservationViewModel ToViewModel(this AdminGuestReservationDto reservation);

        [MapProperty("ReservationDate.Hour", nameof(MyReservationsViewModel.ReservationHour))]
        public static partial MyReservationsViewModel ToViewModel(this UserReservationDto reservation);
    }
}
