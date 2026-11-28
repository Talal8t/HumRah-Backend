using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using fyp_Humrah.DTOs.RealTime;

namespace fyp_Humrah.Hubs
{
    // Hub: client aur server ke real-time methods ka endpoint.
    // Authorize: bina valid JWT ke connection allow nahi hoga.
    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]
    public class HumRahHub : Hub
    {
        // Hub har invocation par naya ban sakta hai.
        // Is ke fields mein permanent user state save nahi karni.
        private readonly ILogger<HumRahHub> _logger;

        public HumRahHub(ILogger<HumRahHub> logger)
        {
            _logger = logger;
        }

        // Context: current connection ki identity aur connection ID.
        // UserIdentifier custom IUserIdProvider se milti hai.
        private string OwnUserId()
        {
            if (Context.UserIdentifier == null)
                throw new HubException("Invalid authenticated user.");

            return Context.UserIdentifier;
        }

        // Group: connections ka logical collection.
        // Client ko arbitrary group name dene ki permission nahi.
        // Sirf apne authenticated user ki devices ka private group.
        private string OwnGroup()
        {
            return "user:" + OwnUserId();
        }

        // OnConnectedAsync: har nayi connection par execute hota hai.
        // Reconnect par connection ID aur membership nayi ho sakti hai.
        public override async Task OnConnectedAsync()
        {
            if (Context.UserIdentifier == null)
            {
                Context.Abort();
                return;
            }

            // Groups.AddToGroupAsync connection ko group mein add karta.
            // Yeh group sirf apne user ki devices ke liye hai.
            await Groups.AddToGroupAsync(
                Context.ConnectionId, OwnGroup());

            _logger.LogDebug("HumRah realtime connection opened.");
            await base.OnConnectedAsync();
        }

        // OnDisconnectedAsync: connection close hone ka callback.
        // SignalR disconnected connection ki groups khud remove karta.
        // Disconnect ka matlab ride cancel ya user logout nahi hota.
        public override async Task OnDisconnectedAsync(
            Exception? exception)
        {
            _logger.LogDebug("HumRah realtime connection closed.");
            await base.OnDisconnectedAsync(exception);
        }

        // Hub invocation: client method call karke response le sakta hai.
        // Ping network connectivity check hai, GPS ya DB health nahi.
        public DateTimeOffset Ping()
        {
            OwnUserId();
            return DateTimeOffset.UtcNow;
        }

        // Clients.Caller: sirf current connection ko event dena.
        // Reconnect ke baad client apna full state refresh kar sakta hai.
        public async Task RequestSync()
        {
            OwnUserId();
            await Clients.Caller.SendAsync("RealtimeChanged",
                new RealtimeChangedDto
                {
                    Resource = "All",
                    ServerTime = DateTimeOffset.UtcNow
                });
        }

        // Clients.Group: selected group ki connections ko event dena.
        // Is method se user sirf apni devices refresh karwa sakta hai.
        // Koi client doosre user ya ride ko target nahi kar sakta.
        public async Task SyncMyDevices()
        {
            await Clients.Group(OwnGroup()).SendAsync(
                "RealtimeChanged", new RealtimeChangedDto
                {
                    Resource = "All",
                    ServerTime = DateTimeOffset.UtcNow
                });
        }
    }
}
