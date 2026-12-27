using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using restaurant_reservation.Models;
using restaurant_reservation_api.Data;

namespace restaurant_reservation.Tests.Data;

[Collection(PostgresCollection.Name)]
public class SeedDataTests(PostgresFixture postgres)
{
    [Fact]
    public async Task InitializeAsync_EmptyDatabase_SeedsOnceEvenWhenRunTwice()
    {
        var connectionString = await postgres.CreateDatabaseAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<RestaurantContext>(options => options.UseNpgsql(connectionString));
        services.AddIdentityCore<AppUser>()
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<RestaurantContext>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        await context.Database.MigrateAsync();
        await SeedData.InitializeAsync(context, userManager, "admin@example.com", "Test123!");
        await SeedData.InitializeAsync(context, userManager, "admin@example.com", "Test123!");

        Assert.Equal(6, await context.Tables.CountAsync());
        Assert.Equal(2, await context.Menus.CountAsync());
        Assert.Equal(4, await context.Foods.CountAsync());
        Assert.Equal(4, await context.Drinks.CountAsync());
        Assert.Single(await userManager.GetUsersInRoleAsync("Admin"));
    }
}
