using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Filters
{
    public class AccountFilter : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            string uid = context.HttpContext.User.FindFirst(Global.Uid)?.Value ?? "";
            string accountUid = "";

            if (context.HttpContext.Request.Headers.ContainsKey(Application.UidHeader))
            {
                accountUid = context.HttpContext.Request.Headers[Application.UidHeader];
            }

            if (uid == accountUid && uid?.Length > 0 && accountUid.Length > 0)
            {
                await next();
            }
            else
            {
                context.Result = new UnauthorizedResult();
            }
        }
    }
}
