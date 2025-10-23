namespace HumHum.Backend.Models
{
    public class NotificationMessage
    {
        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicMessage { get; set; }

        public string EnglishMessage { get; set; }

        public string Link { get; set; }

        public object Data { get; set; }
    }
}
