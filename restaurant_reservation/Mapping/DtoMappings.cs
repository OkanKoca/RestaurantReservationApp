using restaurant_reservation.Dto;
using restaurant_reservation.Models;
using restaurant_reservation_api.Dto;
using Riok.Mapperly.Abstractions;

namespace restaurant_reservation_api.Mapping
{
    // Target: the build warns when a DTO property has no source.
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
    public static partial class DtoMappings
    {
        [MapProperty("ReservationDate.Hour", nameof(UserReservationDto.ReservationHour))]
        public static partial UserReservationDto ToDto(this UserReservation reservation);

        [MapProperty("Customer.FullName", nameof(AdminUserReservationDto.CustomerName))]
        [MapProperty("Customer.PhoneNumber", nameof(AdminUserReservationDto.CustomerPhone))]
        [MapProperty("ReservationDate.Hour", nameof(AdminUserReservationDto.ReservationHour))]
        public static partial AdminUserReservationDto ToAdminDto(this UserReservation reservation);

        [MapProperty("ReservationDate.Hour", nameof(AdminGuestReservationTableDto.ReservationHour))]
        public static partial AdminGuestReservationTableDto ToAdminDto(this GuestReservation reservation);

        public static partial TableDto ToDto(this Table table);

        public static partial FoodDto ToDto(this Food food);

        public static partial DrinkDto ToDto(this Drink drink);

        // The CopyTo methods leave Id out: the database assigns it, and EF Core refuses to change it.
        [MapperIgnoreTarget(nameof(Table.Id))]
        [MapperIgnoreTarget(nameof(Table.UserReservations))]
        [MapperIgnoreTarget(nameof(Table.GuestReservations))]
        [MapperIgnoreTarget(nameof(Table.ReservedSlots))]
        [MapperIgnoreTarget(nameof(Table.ReservedUntil))]
        public static partial void CopyTo(this TableDto dto, Table table);

        [MapperIgnoreTarget(nameof(Food.Id))]
        [MapperIgnoreTarget(nameof(Food.Menu))]
        public static partial void CopyTo(this FoodDto dto, Food food);

        [MapperIgnoreTarget(nameof(Drink.Id))]
        [MapperIgnoreTarget(nameof(Drink.Menu))]
        public static partial void CopyTo(this DrinkDto dto, Drink drink);
    }
}
