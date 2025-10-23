using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech
{
    public class GrubtechError
    {
        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("field")]
        public string Field { get; set; }
    }
}
