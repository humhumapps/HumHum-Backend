using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.TransportGeneralAuthority
{
    public class TGAApiResult
    {
        [JsonProperty("Valid")]
        public bool Valid { get; set; }

        public string RejectionReason { get; set; }
    }
}
