using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace restaurant_reservation_api.Hubs
{
    [Authorize(Roles = "Admin")]
    public class AdminHub : Hub
    {
    }
}
