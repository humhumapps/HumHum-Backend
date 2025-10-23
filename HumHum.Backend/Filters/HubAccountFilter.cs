using Microsoft.AspNetCore.SignalR;
using System;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Filters
{
    public class HubAccountFilter : IHubFilter
    {
        public async ValueTask<object> InvokeMethodAsync(HubInvocationContext context,
            Func<HubInvocationContext, ValueTask<object>> next)
        {
            try
            {
                string uid = context.Context.User.FindFirst(Global.Uid)?.Value ?? "";

                string accountUid = "";

                var httpContext = context.Context.GetHttpContext();

                if (httpContext.Request.Query.ContainsKey(Global.Uid))
                {
                    accountUid = httpContext.Request.Query[Global.Uid];
                }

                if (uid == accountUid && uid?.Length > 0 && accountUid.Length > 0)
                {
                    return await next(context);
                }
                else
                {
                    throw new Exception("Unauthorized access");
                }
            }
            catch
            {
                throw;
            }
        }
    }
}
