namespace HumHum.Backend.Models
{
    public class TelegramApiConfiguration
    {
        public bool IsEnabled { get; set; }

        public string ApiUrl { get; set; }

        public string ApiKey { get; set; }

        public string ChatId { get; set; }
    }
}
