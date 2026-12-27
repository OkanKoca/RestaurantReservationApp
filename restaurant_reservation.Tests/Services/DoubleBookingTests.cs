using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Data.Concrete;
using restaurant_reservation.Dto;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation.Services.Concrete;
using restaurant_reservation.Tests.Data;
using restaurant_reservation_api.Data;
using restaurant_reservation_api.Messaging;

namespace restaurant_reservation.Tests.Services;

[Collection(PostgresCollection.Name)]
public sealed class DoubleBookingTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTime Tomorrow = DateTime.Today.AddDays(1);

    private ServiceProvider _provider = null!;
    private int _customerId;

    public async Task InitializeAsync()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<RestaurantContext>(options => options.UseNpgsql(connectionString));
        services.AddIdentityCore<AppUser>().AddRoles<AppRole>().AddEntityFrameworkStores<RestaurantContext>();
        services.AddSingleton(Mock.Of<IMapper>());
        services.AddSingleton(Mock.Of<IRabbitMQPublisher>());
        services.AddScoped<ITableRepository, TableRepository>();
        services.AddScoped<IUserReservationRepository, UserReservationRepository>();
        services.AddScoped<IGuestReservationRepository, GuestReservationRepository>();
        services.AddScoped<IUserReservationService, UserReservationService>();
        services.AddScoped<IGuestReservationService, GuestReservationService>();
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();
        await context.Database.MigrateAsync();

        var customer = new AppUser { UserName = "member", FirstName = "Test", LastName = "Member" };
        context.Users.Add(customer);
        context.Tables.AddRange(new Table { Number = 1, Seats = 4 }, new Table { Number = 2, Seats = 4 });
        await context.SaveChangesAsync();
        _customerId = customer.Id;
    }

    [Theory]
    [InlineData("12:00")]
    [InlineData("13:00")]
    [InlineData("14:00")]
    public async Task ConcurrentMemberAndGuestRequests_NeverShareATable(string hour)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = Enumerable.Range(0, 12)
            .Select(i => Task.Run(async () =>
            {
                await start.Task;
                return i % 2 == 0 ? await BookAsMember(hour) : await BookAsGuest(hour);
            }))
            .ToList();

        start.SetResult();
        var results = await Task.WhenAll(requests);

        Assert.Equal(2, results.Count(success => success));
        Assert.Equal(2, BookedTableIds().Distinct().Count());
        Assert.Equal(2, BookedTableIds().Count);
    }

    [Fact]
    public void TryAdd_TableTaken_ReturnsFalseAndNextTableStillWorks()
    {
        using var scope = _provider.CreateScope();
        var tables = scope.ServiceProvider.GetRequiredService<ITableRepository>().Tables().ToList();
        var guests = scope.ServiceProvider.GetRequiredService<IGuestReservationRepository>();
        var members = scope.ServiceProvider.GetRequiredService<IUserReservationRepository>();

        Assert.True(guests.TryAdd(NewGuestReservation(tables[0])));
        Assert.False(members.TryAdd(NewMemberReservation(tables[0])));
        Assert.True(members.TryAdd(NewMemberReservation(tables[1])));

        Assert.Equal([tables[0].Id, tables[1].Id], BookedTableIds().Order());
    }

    [Fact]
    public void TryUpdate_ToTakenHour_ReturnsFalseAndKeepsOldHour()
    {
        int laterId;
        using (var scope = _provider.CreateScope())
        {
            var table = scope.ServiceProvider.GetRequiredService<ITableRepository>().Tables().First();
            var guests = scope.ServiceProvider.GetRequiredService<IGuestReservationRepository>();
            var later = NewGuestReservation(table, hour: 20);

            Assert.True(guests.TryAdd(NewGuestReservation(table, hour: 19)));
            Assert.True(guests.TryAdd(later));
            laterId = later.Id;

            later.ReservationDate = Tomorrow.AddHours(19);
            Assert.False(guests.TryUpdate(later));
        }

        using (var scope = _provider.CreateScope())
        {
            var guests = scope.ServiceProvider.GetRequiredService<IGuestReservationRepository>();
            var later = guests.GetById(laterId);
            Assert.Equal(20, later.ReservationDate.Hour);

            later.ReservationDate = Tomorrow.AddHours(21);
            Assert.True(guests.TryUpdate(later));
        }
    }

    [Fact]
    public async Task DeletedReservation_FreesItsTable()
    {
        Assert.True(await BookAsGuest("15:00"));
        Assert.True(await BookAsGuest("15:00"));
        Assert.False(await BookAsMember("15:00"));

        using (var scope = _provider.CreateScope())
        {
            var guests = scope.ServiceProvider.GetRequiredService<IGuestReservationRepository>();
            guests.Delete(guests.GuestReservations().First().Id);
        }

        Assert.True(await BookAsMember("15:00"));
    }

    private static GuestReservation NewGuestReservation(Table table, int hour = 19) => new()
    {
        FullName = "Test Guest",
        Email = "guest@example.com",
        PhoneNumber = "1234567890",
        NumberOfGuests = 2,
        ReservationDate = Tomorrow.AddHours(hour),
        TableId = table.Id,
        Table = table
    };

    private static UserReservation NewMemberReservation(Table table) => new()
    {
        NumberOfGuests = 2,
        ReservationDate = Tomorrow.AddHours(19),
        TableId = table.Id,
        Table = table
    };

    private async Task<bool> BookAsMember(string hour)
    {
        using var scope = _provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserReservationService>();
        var dto = new UserReservationDto { ReservationDate = Tomorrow, ReservationHour = hour, NumberOfGuests = 2 };

        return (await service.CreateUserReservationAsync(_customerId, dto)).Success;
    }

    private async Task<bool> BookAsGuest(string hour)
    {
        using var scope = _provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IGuestReservationService>();
        var dto = new GuestReservationDto
        {
            FullName = "Test Guest",
            Email = "guest@example.com",
            PhoneNumber = "1234567890",
            ReservationDate = Tomorrow,
            ReservationHour = hour,
            NumberOfGuests = 2
        };

        return (await service.CreateGuestReservationAsync(dto)).Success;
    }

    private List<int> BookedTableIds()
    {
        using var scope = _provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();

        return context.Reservations.Select(r => r.TableId).ToList()
            .Concat(context.GuestReservations.Select(r => r.TableId).ToList())
            .ToList();
    }

    public Task DisposeAsync() => _provider.DisposeAsync().AsTask();
}
