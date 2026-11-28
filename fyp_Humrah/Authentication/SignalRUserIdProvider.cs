using System.Globalization;
using Microsoft.AspNetCore.SignalR;

namespace fyp_Humrah.Authentication
{
    // IUserIdProvider: connection ko permanent database UserId se map
    // karta hai. HumRah ka JWT sub claim integer UserId rakhta hai.
    public class SignalRUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            // Authentication middleware ne token verify kar diya hai.
            if (connection.User?.Identity?.IsAuthenticated != true)
                return null;

            string? sub = connection.User.FindFirst("sub")?.Value;

            // Invalid claim ko kisi user ka ID nahi banana.
            if (!int.TryParse(sub, NumberStyles.None,
                    CultureInfo.InvariantCulture, out int userId) ||
                userId <= 0)
            {
                return null;
            }

            // Har device par same user ki canonical ID same hogi.
            return userId.ToString(CultureInfo.InvariantCulture);
        }
    }
}
