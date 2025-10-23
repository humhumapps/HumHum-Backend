using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.Services
{
    public class BackgroundServicesStringLocalizer<TResourceSource> : IStringLocalizer<TResourceSource>
    {
        private readonly IStringLocalizer _localizer;

        public BackgroundServicesStringLocalizer(IStringLocalizerFactory factory)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            _localizer = factory.Create("BackgroundServicesResources", "HumHum.Backend");
        }

        public LocalizedString this[string name]
        {
            get
            {
                if (name == null)
                {
                    throw new ArgumentNullException(nameof(name));
                }

                return _localizer[name];
            }
        }

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                if (name == null)
                {
                    throw new ArgumentNullException(nameof(name));
                }

                return _localizer[name, arguments];
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return _localizer.GetAllStrings();
        }

        public LocalizedString GetLocalizedString(string key)
        {
            return _localizer[key];
        }
    }
}
