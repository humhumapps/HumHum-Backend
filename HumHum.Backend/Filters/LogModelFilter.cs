using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Filters
{
    public class LogModelFilter : Attribute, IAsyncAuthorizationFilter
    {
        private readonly ILogger logger;
        public LogModelFilter(ILoggerFactory loggerFactory)
        {
            logger = loggerFactory.CreateLogger<LogModelFilter>();
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            try
            {
                HttpRequest request = context.HttpContext.Request;

                request.EnableBuffering();

                using StreamReader reader = new StreamReader(request.Body, Encoding.UTF8, true, 1024, true);

                string body = await reader.ReadToEndAsync();

                request.Body.Seek(0, SeekOrigin.Begin);

                logger.LogInformation("LogModelFilter:{0}{1}", Environment.NewLine, body);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to log model");
            }
        }
    }
}
