using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechQuantityInfo
    {
        [JsonProperty("maxPermitted")]
        public int MaxPermitted { get; set; }

        [JsonProperty("minPermitted")]
        public int MinPermitted { get; set; }
    }
}
