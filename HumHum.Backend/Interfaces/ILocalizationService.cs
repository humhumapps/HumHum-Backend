using System;
using System.Collections.Generic;

namespace HumHum.Backend.Interfaces
{
    public interface ILocalizationService : IDisposable
    {
        string GetLocalizedString(string key, string culture);

        Dictionary<string, string> GetLocalizedStrings(string[] stringKeys, string culture);
    }
}
