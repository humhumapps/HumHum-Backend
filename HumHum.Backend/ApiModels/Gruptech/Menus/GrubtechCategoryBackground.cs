using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechCategoryBackground
    {
        [JsonProperty("type")]
        public GrubtechItemBackgroundType Type { get; set; }

        [JsonProperty("value")]
        public string Value { get; set; }
    }
}
