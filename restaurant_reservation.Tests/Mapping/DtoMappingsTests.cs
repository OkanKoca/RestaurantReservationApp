using restaurant_reservation.Models;
using restaurant_reservation_api.Dto;
using restaurant_reservation_api.Mapping;
using Xunit;

namespace restaurant_reservation.Tests.Mapping;

public class DtoMappingsTests
{
    [Fact]
    public void ToAdminDto_FillsCustomerAndHour()
    {
        var dto = CreateReservation(new AppUser
        {
            Id = 7,
            FirstName = "Ada",
            LastName = "Yilmaz",
            Email = "ada@example.com",
            PhoneNumber = "5550000000"
        }).ToAdminDto();

        Assert.Equal(7, dto.CustomerId);
        Assert.Equal("Ada Yilmaz", dto.CustomerName);
        Assert.Equal("ada@example.com", dto.CustomerEmail);
        Assert.Equal("5550000000", dto.CustomerPhone);
        Assert.Equal("19", dto.ReservationHour);
    }

    [Fact]
    public void ToAdminDto_WithoutCustomer_LeavesCustomerFieldsEmpty()
    {
        var dto = CreateReservation(customer: null).ToAdminDto();

        Assert.Equal(0, dto.CustomerId);
        Assert.Null(dto.CustomerName);
        Assert.Null(dto.CustomerPhone);
    }

    [Fact]
    public void CopyTo_KeepsTheEntityId()
    {
        var food = new Food { Id = 5, Name = "Old" };

        new FoodDto { Id = 9, Name = "New", MenuId = 2, IsVegan = true }.CopyTo(food);

        Assert.Equal(5, food.Id);
        Assert.Equal("New", food.Name);
        Assert.Equal(2, food.MenuId);
        Assert.True(food.IsVegan);
    }

    private static UserReservation CreateReservation(AppUser? customer) => new()
    {
        Customer = customer,
        ReservationDate = new DateTime(2030, 1, 1, 19, 0, 0),
        NumberOfGuests = 2
    };
}
