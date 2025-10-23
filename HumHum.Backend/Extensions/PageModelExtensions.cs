using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading;

namespace HumHum.Backend.Extensions
{
    public static class PageModelExtensions
    {
        public static bool IsRightToLeft(this PageModel _)
        {
            return Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft;
        }

        public static bool IsCurrentLanguage(this PageModel _, string languageTag)
        {
            return Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName == languageTag.ToLower();
        }
    }
}
