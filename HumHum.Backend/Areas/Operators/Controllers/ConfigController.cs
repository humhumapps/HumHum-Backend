using HumHum.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Threading;

namespace HumHum.Backend.Areas.Operators.Controllers
{
    [Area("Operators")]
    [AllowAnonymous]
    public class ConfigController : Controller
    {
        private readonly ServerConfiguration configuration;

        public ConfigController(IOptions<ServerConfiguration> configuration)
        {
            this.configuration = configuration.Value;
        }

        [HttpGet]
        public JsonResult GetConfiguration()
        {
            configuration.Language = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName;

            return new JsonResult(configuration);
        }
    }
}
