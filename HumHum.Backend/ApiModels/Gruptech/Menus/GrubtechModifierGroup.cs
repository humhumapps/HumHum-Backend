using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechModifierGroup
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public GrubtechMultiLingualText Name { get; set; }

        [JsonProperty("quantityInfo")]
        public GrubtechQuantityInfo QuantityInfo { get; set; }

        [JsonProperty("modifiers")]
        public List<string> Modifiers { get; set; }

        [JsonProperty("tags")]
        public List<string> Tags { get; set; }
    }
}
