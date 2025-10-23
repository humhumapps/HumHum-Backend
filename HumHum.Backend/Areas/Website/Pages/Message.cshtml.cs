using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HumHum.Backend.Areas.Website.Pages
{
    public class MessageModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public bool Result { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Message { get; set; }

        [BindProperty(SupportsGet = true)]
        public string TargetArea { get; set; }

        [BindProperty(SupportsGet = true)]
        public string TargetPage { get; set; }

        public void OnGet(bool Result, string Message, string TargetArea, string TargetPage)
        {
            this.Result = Result;
            this.Message = Message;
            this.TargetArea = TargetArea;
            this.TargetPage = TargetPage;
        }
    }
}
