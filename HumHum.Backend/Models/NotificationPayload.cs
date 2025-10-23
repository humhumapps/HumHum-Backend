using Newtonsoft.Json;

namespace HumHum.Backend.Models
{
    public class NotificationPayload
    {
        [JsonProperty(PropertyName = "title")]
        public string Title { get; set; }

        [JsonProperty(PropertyName = "body")]
        public string Body { get; set; }

        [JsonProperty(PropertyName = "sound")]
        public string Sound { get; set; }
    }
}
