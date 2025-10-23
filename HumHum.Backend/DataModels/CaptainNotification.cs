using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsNotifications")]
    public class CaptainNotification : DatabaseDocument
    {
        public ObjectId CaptainId { get; set; }

        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicMessage { get; set; }

        public string EnglishMessage { get; set; }

        public string ArabicHtmlContent { get; set; }

        public string EnglishHtmlContent { get; set; }

        public string Link { get; set; }

        public Dictionary<string, string> Data { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ExpirationDate { get; set; }

        public bool IsRead { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Time { get; set; }
    }
}
