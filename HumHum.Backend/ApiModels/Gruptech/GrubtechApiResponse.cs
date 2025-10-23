using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech
{
    public class GrubtechApiResponse
    {
        [JsonProperty("reason")]
        public string Reason { get; set; }

        [JsonProperty("note")]
        public string Note { get; set; }
    }
}
