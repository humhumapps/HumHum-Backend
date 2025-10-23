using HumHum.Backend.Misc;
using Microsoft.AspNetCore.SignalR;

namespace HumHum.Backend.Services
{
    public class DatabaseIdUserIdProvider : IUserIdProvider
    {
        public virtual string GetUserId(HubConnectionContext connection)
        {
            return connection.User?.FindFirst(Const.Parameters.Id)?.Value;
        }
    }
}
