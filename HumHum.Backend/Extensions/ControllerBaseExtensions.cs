using Microsoft.AspNetCore.Mvc;
using System.Threading;

namespace HumHum.Backend.Extensions
{
    public static class ControllerBaseExtensions
    {
        public static bool IsCurrentLanguage(this ControllerBase _, string languageTag)
        {
            return Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName == languageTag.ToLower();
        }
    }
}
