using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HumHum.Backend.ApiModels.Grubtech
{
    public class GrubtechMultiLingualText
    {
        [JsonProperty("translations")]
        public Dictionary<string, string> Translations { get; set; }

        public string GetLocalizedString(string languageCode, string countryCode)
        {
            string languageCountryCode = $"{languageCode}-{countryCode}";

            if (Translations.ContainsKey(languageCountryCode))
            {
                return Translations[languageCountryCode] ?? "";
            }

            string key = Translations.Keys.FirstOrDefault(k => k.Contains(languageCode, StringComparison.InvariantCultureIgnoreCase));

            return key != null ? Translations[key] : Translations?.FirstOrDefault().Value ?? "";
        }
    }
}
