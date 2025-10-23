using HumHum.Backend.Misc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;

namespace HumHum.Backend.Areas.Website.Pages
{
    public class SetLanguageModel : PageModel
    {
        public IActionResult OnGet(string language, string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return RedirectToPage("/Index", new { area = "Website" });
            }
            else if (string.IsNullOrWhiteSpace(language) ||
                !new List<string>() { Const.Application.ArabicLanguage, Const.Application.EnglishLanguage }.Contains(language))
            {
                return LocalRedirect(returnUrl);
            }

            Response.Cookies.Append(
                Const.Application.LanguageCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(language)),
                new CookieOptions
                {
                    IsEssential = true,
                    HttpOnly = false,
                    SameSite = SameSiteMode.Lax
                });

            return LocalRedirect(returnUrl);
        }
    }
}
