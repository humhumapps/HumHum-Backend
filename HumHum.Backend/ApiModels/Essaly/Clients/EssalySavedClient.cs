using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Essaly.Clients
{
    public class EssalySavedClient
    {
        public string Id { get; set; }

        public string CountryCode { get; set; }

        [JsonProperty("mobileNo")]
        public string MobileNumber { get; set; }
    }
}
