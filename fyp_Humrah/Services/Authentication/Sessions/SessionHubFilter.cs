using Microsoft.AspNetCore.SignalR;
namespace fyp_Humrah.Services.Authentication.Sessions;
public class SessionHubFilter(AuthSessionService sessions,SessionConnections connections):IHubFilter
{
    private async Task<Guid> ValidateAsync(HubCallerContext context)
    {
        if(!sessions.Enabled)return Guid.Empty;
        if(!await sessions.IsActiveAsync(context.User) || !Guid.TryParse(context.User?.FindFirst("sid")?.Value,out Guid sid))
        {context.Abort();throw new HubException("Session expired or revoked.");}
        return sid;
    }
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext context,Func<HubInvocationContext,ValueTask<object?>> next)
    {await ValidateAsync(context.Context);return await next(context);}
    public async Task OnConnectedAsync(HubLifetimeContext context,Func<HubLifetimeContext,Task> next)
    {
        Guid sid=await ValidateAsync(context.Context);
        if(sid!=Guid.Empty)connections.Add(sid,context.Context.ConnectionId,context.Context.Abort);
        try {await next(context);}catch{connections.Remove(sid,context.Context.ConnectionId);throw;}
    }
    public async Task OnDisconnectedAsync(HubLifetimeContext context,Exception? error,Func<HubLifetimeContext,Exception?,Task> next)
    {
        if(Guid.TryParse(context.Context.User?.FindFirst("sid")?.Value,out Guid sid))connections.Remove(sid,context.Context.ConnectionId);
        await next(context,error);
    }
}
