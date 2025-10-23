using HumHum.Backend.Misc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Managers.Pages.Account
{
    public class LogoutModel : PageModel
    {
        public async Task<IActionResult> OnGet()
        {
            await HttpContext.SignOutAsync(Const.Global.ManagersScheme);
            return Redirect("/Managers/Account/Login");
        }
    }
}
