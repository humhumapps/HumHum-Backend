using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Essaly.Clients
{
    public class EssalyClient
    {
        public int Client { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string FirstNameAr { get; set; }

        public string LastNameAr { get; set; }

        public string Email { get; set; }

        public string CountryCode { get; set; }

        [JsonProperty("mobileNo")]
        public string MobileNumber { get; set; }

        public string Password { get; set; }

        public string DeviceId { get; set; }

        public string FcmRegToken { get; set; }

        public string Lang { get; set; }

        public int GroupId { get; set; }
    }
}
