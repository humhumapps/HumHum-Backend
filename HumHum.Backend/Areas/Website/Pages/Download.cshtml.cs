using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using UAParser;

namespace HumHum.Backend.Areas.Website.Pages
{
    public class DownloadModel : PageModel
    {
        private readonly IConfiguration configuration;

        public DownloadModel(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public IActionResult OnGet()
        {
            ClientInfo clientInfo;

            try
            {
                Parser parser = Parser.GetDefault();

                clientInfo = parser.Parse(Request.Headers["User-Agent"]);
            }
            catch
            {
                clientInfo = null;
            }

            if (clientInfo?.OS.Family == "Android")
            {
                return Redirect(configuration["ClientAndroidAppUrl"]);
            }
            else if (clientInfo?.OS.Family == "iOS")
            {
                return Redirect(configuration["ClientiOSAppUrl"]);
            }

            return RedirectToPage("/Index");
        }
    }
}
