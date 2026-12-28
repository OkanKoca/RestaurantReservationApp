using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace restaurant_reservation_api.Hubs
{
    /// <summary>
    /// Kullanıcılara özel bildirimler için SignalR Hub.
    /// Alıcı, istemcinin gönderdiği bir ID ile değil, token'daki kullanıcı ile belirlenir.
    /// </summary>
    [Authorize]
    public class UserNotificationHub : Hub
    {
    }
}
