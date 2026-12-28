using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using restaurant_reservation.Models;
using restaurant_reservation.Tests.Data;
using restaurant_reservation_api.Messaging;

namespace restaurant_reservation.Tests.Hubs;

[Collection(PostgresCollection.Name)]
public sealed class HubAuthorizationTests(PostgresFixture postgres) : IAsyncLifetime
{
    private WebApplicationFactory<Program> _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Restaurant", connectionString)
            .ConfigureTestServices(services =>
            {
                services.Remove(services.Single(s => s.ImplementationType == typeof(EmailConsumerService)));
                services.AddSingleton(Mock.Of<IRabbitMQPublisher>());
            }));
        _client = _app.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    }

    [Theory]
    [InlineData("adminHub", null, HttpStatusCode.Unauthorized)]
    [InlineData("adminHub", "Customer", HttpStatusCode.Forbidden)]
    [InlineData("adminHub", "Admin", HttpStatusCode.OK)]
    [InlineData("userNotificationHub", null, HttpStatusCode.Unauthorized)]
    [InlineData("userNotificationHub", "Customer", HttpStatusCode.OK)]
    public async Task Hub_AcceptsOnlyAllowedUsers(string hub, string? role, HttpStatusCode expected)
    {
        var hubToken = role switch
        {
            "Admin" => await GetHubTokenAsync(await LoginAsAdminAsync()),
            "Customer" => await GetHubTokenAsync(await RegisterAsync("a@example.com")),
            _ => null
        };

        var response = await _client.PostAsync($"/{hub}/negotiate?negotiateVersion=1&access_token={hubToken}", null);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/users/profile")]
    [InlineData("POST", "/api/users/hub-token")]
    public async Task HubToken_IsRejectedByTheRestOfTheApi(string method, string path)
    {
        var loginToken = await RegisterAsync("a@example.com");

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(method, path, loginToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(method, path, await GetHubTokenAsync(loginToken))).StatusCode);
    }

    [Fact]
    public async Task StatusChange_NotifiesOnlyTheOwner()
    {
        var owner = await RegisterAsync("owner@example.com");
        var other = await RegisterAsync("other@example.com");
        await using var ownerConnection = Connect(owner);
        await using var otherConnection = Connect(other);
        var ownerNotified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var otherNotifications = 0;
        ownerConnection.On<JsonElement>("ReservationStatusChanged", _ => ownerNotified.TrySetResult());
        otherConnection.On<JsonElement>("ReservationStatusChanged", _ => Interlocked.Increment(ref otherNotifications));
        await ownerConnection.StartAsync();
        await otherConnection.StartAsync();

        var booking = new { reservationDate = DateTime.Today.AddDays(1), numberOfGuests = 2, reservationHour = "19:00" };
        var created = await SendAsync("POST", "/api/UserReservation", owner, booking);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await SendAsync("PUT", $"/api/UserReservation/{created.Headers.Location!.Segments[^1]}/status", await LoginAsAdminAsync());

        await ownerNotified.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(0, otherNotifications);
    }

    private HubConnection Connect(string loginToken) => new HubConnectionBuilder()
        .WithUrl("https://localhost/userNotificationHub", options =>
        {
            options.Transports = HttpTransportType.LongPolling;
            options.HttpMessageHandlerFactory = _ => _app.Server.CreateHandler();
            options.AccessTokenProvider = async () => await GetHubTokenAsync(loginToken);
        })
        .Build();

    private async Task<string> RegisterAsync(string email)
    {
        var user = new { firstName = "Test", lastName = "User", phone = "1", email, password = "Test123!" };
        (await _client.PostAsJsonAsync("/api/users/register", user)).EnsureSuccessStatusCode();
        return await LoginAsync(email, "Test123!");
    }

    private Task<string> LoginAsAdminAsync()
    {
        var admin = _app.Services.GetRequiredService<IConfiguration>().GetSection("SeedAdmin");
        return LoginAsync(admin["Email"]!, admin["Password"]!);
    }

    private async Task<string> LoginAsync(string email, string password) =>
        await ReadTokenAsync(await _client.PostAsJsonAsync("/api/users/login", new { email, password }));

    private async Task<string> GetHubTokenAsync(string loginToken) =>
        await ReadTokenAsync(await SendAsync("POST", "/api/users/hub-token", loginToken));

    private static async Task<string> ReadTokenAsync(HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

    private Task<HttpResponseMessage> SendAsync(string method, string path, string token, object? body = null) =>
        _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            Content = body == null ? null : JsonContent.Create(body)
        });

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }
}
