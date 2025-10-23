using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechTimePeriod
    {
        [JsonProperty("start")]
        public string Start { get; set; }

        [JsonProperty("end")]
        public string End { get; set; }
    }
}
