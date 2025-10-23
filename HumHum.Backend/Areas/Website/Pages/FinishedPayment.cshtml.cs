using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HumHum.Backend.Areas.Website.Pages
{
    public class FinishedPaymentModel : PageModel
    {
        [FromQuery]
        public bool Result { get; set; }

        [FromQuery]
        public string Message { get; set; }

        public void OnGet()
        {
        }
    }
}
