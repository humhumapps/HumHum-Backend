using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    public class OrderChatMessage : DatabaseDocument
    {
        public ObjectId UserId { get; set; }

        [BsonIgnore]
        public ObjectId OrderId { get; set; }

        public AccountType AccountType { get; set; }

        public string Message { get; set; }

        public MessageType MessageType { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime SendTime { get; set; }
    }
}
