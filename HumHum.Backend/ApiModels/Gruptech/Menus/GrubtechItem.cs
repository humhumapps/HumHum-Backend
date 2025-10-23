using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechItem
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public GrubtechMultiLingualText Name { get; set; }

        [JsonProperty("description")]
        public GrubtechMultiLingualText Description { get; set; }

        [JsonProperty("classifications")]
        public List<GrubtechItemClassification> Classifications { get; set; }

        [JsonProperty("imageUrl")]
        public string ImageUrl { get; set; }

        [JsonProperty("priceInfo")]
        public GrubtechPriceInfo PriceInfo { get; set; }

        [JsonProperty("externalData")]
        public string ExternalData { get; set; }

        [JsonProperty("modifierGroups")]
        public List<string> ModifierGroups { get; set; }

        [JsonProperty("quantityInfo")]
        public GrubtechQuantityInfo QuantityInfo { get; set; }

        [JsonProperty("type")]
        public GrubtechItemType Type { get; set; }

        [JsonProperty("unavailableStoreIds")]
        public List<string> UnavailableStoreIds { get; set; }

        [JsonProperty("tags")]
        public List<string> Tags { get; set; }
    }
}
