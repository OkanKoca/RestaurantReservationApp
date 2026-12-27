using Microsoft.EntityFrameworkCore;
using restaurant_reservation.Data.Concrete;
using restaurant_reservation.Models;
using restaurant_reservation_api.Data;

namespace restaurant_reservation.Tests.Data;

[Collection(PostgresCollection.Name)]
public class FoodRepositoryTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Add_MissingMenu_ThrowsToCaller()
    {
        await using var context = new RestaurantContext(
            new DbContextOptionsBuilder<RestaurantContext>().UseNpgsql(await postgres.CreateDatabaseAsync()).Options);
        await context.Database.EnsureCreatedAsync();

        var food = new Food { Name = "Soup", Description = "Warm", MenuId = 999 };

        Assert.Throws<DbUpdateException>(() => new FoodRepository(context).Add(food));
    }
}
