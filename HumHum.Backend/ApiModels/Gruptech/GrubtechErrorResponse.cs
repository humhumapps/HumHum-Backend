using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech
{
    public class GrubtechErrorResponse
    {
        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("error")]
        public GrubtechError Error { get; set; }

        [JsonProperty("timestamp")]
        public string Timestamp { get; set; }
    }
}
