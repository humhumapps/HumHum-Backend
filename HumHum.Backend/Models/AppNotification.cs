using System;
using System.Collections.Generic;

namespace HumHum.Backend.Models
{
    public class AppNotification
    {
        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicMessage { get; set; }

        public string EnglishMessage { get; set; }

        public string ArabicHtmlContent { get; set; }

        public string EnglishHtmlContent { get; set; }

        public string Link { get; set; }

        public Dictionary<string, string> Data { get; set; }

        public DateTime? ExpirationDate { get; set; }

        public bool IsRead { get; set; }

        public DateTime Time { get; set; }
    }
}
