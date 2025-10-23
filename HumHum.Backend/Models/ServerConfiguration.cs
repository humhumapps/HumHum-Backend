namespace HumHum.Backend.Models
{
    public class ServerConfiguration
    {
        public string Domain { get; set; }

        public string WebsiteUrl { get; set; }

        public int HttpTimeout { get; set; }

        public string WebPushKey { get; set; }

        public string ApiKey { get; set; }

        public string AuthDomain { get; set; }

        public string ProjectId { get; set; }

        public string StorageBucket { get; set; }

        public string MessagingSenderId { get; set; }

        public string AppId { get; set; }

        public string MeasurementId { get; set; }

        public string Language { get; set; }
    }
}
