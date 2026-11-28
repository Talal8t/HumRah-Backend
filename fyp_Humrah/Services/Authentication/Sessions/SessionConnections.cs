using System.Collections.Concurrent;
namespace fyp_Humrah.Services.Authentication.Sessions;
public class SessionConnections
{
    private readonly ConcurrentDictionary<(Guid,string),Action> _connections=new();
    public void Add(Guid session,string connection,Action abort)=>_connections[(session,connection)]=abort;
    public void Remove(Guid session,string connection)=>_connections.TryRemove((session,connection),out _);
    public void Revoke(Guid session)
    {
        // Server par existing SignalR transport abort karo; sirf client hint par bharosa nahi.
        foreach(var item in _connections.Where(c=>c.Key.Item1==session))
            if(_connections.TryRemove(item.Key,out var abort))abort();
    }
}
