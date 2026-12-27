using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Concrete;
using restaurant_reservation.Models;
using restaurant_reservation_api.Data;

namespace restaurant_reservation.Tests.Data;

public class FoodRepositoryTests
{
    [Fact]
    public void Add_MissingMenu_ThrowsToCaller()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new RestaurantContext(
            new DbContextOptionsBuilder<RestaurantContext>().UseSqlite(connection).Options);
        context.Database.EnsureCreated();

        var food = new Food { Name = "Soup", Description = "Warm", MenuId = 999 };

        Assert.Throws<DbUpdateException>(() => new FoodRepository(context).Add(food));
    }
}
