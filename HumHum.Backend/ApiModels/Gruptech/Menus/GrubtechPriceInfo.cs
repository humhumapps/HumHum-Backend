using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechPriceInfo
    {
        [JsonProperty("price")]
        public decimal Price { get; set; }
    }
}
