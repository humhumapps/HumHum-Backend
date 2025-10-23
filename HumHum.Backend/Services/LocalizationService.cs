using HumHum.Backend.Interfaces;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HumHum.Backend.Services
{
    public class LocalizationService : ILocalizationService, IDisposable
    {
        private readonly IStringLocalizerFactory factory;
        private readonly CultureInfo originalCulture;
        private readonly CultureInfo originalUICulture;

        public LocalizationService(IStringLocalizerFactory factory)
        {
            this.factory = factory;
            originalCulture = CultureInfo.CurrentCulture;
            originalUICulture = CultureInfo.CurrentUICulture;
        }

        public string GetLocalizedString(string key, string culture)
        {
            CultureInfo cultureInfo = new CultureInfo(culture);
            SetCulture(cultureInfo, cultureInfo);

            IStringLocalizer localizer = factory.Create("SharedResource", "HumHum.Backend");

            string localizedString = localizer[key];

            return localizedString;
        }

        public Dictionary<string, string> GetLocalizedStrings(string[] stringKeys, string culture)
        {
            CultureInfo cultureInfo = new CultureInfo(culture);
            SetCulture(cultureInfo, cultureInfo);

            IStringLocalizer localizer = factory.Create("SharedResource", "HumHum.Backend");

            Dictionary<string, string> localizedStrings = stringKeys.ToDictionary(key => key, key => localizer[key].Value);

            return localizedStrings;
        }

        private void SetCulture(CultureInfo culture, CultureInfo uiCulture)
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }

        public void Dispose()
        {
            SetCulture(originalCulture, originalUICulture);
        }
    }
}
