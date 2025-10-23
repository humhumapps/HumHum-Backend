using HumHum.Backend.Misc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Account
{
    public class LogoutModel : PageModel
    {
        public async Task<IActionResult> OnGet()
        {
            await HttpContext.SignOutAsync(Const.Global.AdminsScheme);
            return Redirect("/Admins/Account/Login");
        }
    }
}
