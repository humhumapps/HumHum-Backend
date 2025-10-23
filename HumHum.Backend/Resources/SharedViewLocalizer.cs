using Microsoft.Extensions.Localization;

namespace HumHum.Backend.Resources
{
    public class SharedViewLocalizer
    {
        private readonly IStringLocalizer localizer;

        public SharedViewLocalizer(IStringLocalizerFactory factory)
        {
            localizer = factory.Create("SharedResource", "HumHum.Backend");
        }

        public LocalizedString this[string name] => localizer[name];

        public LocalizedString GetLocalizedString(string key)
        {
            return localizer[key];
        }
    }
}
