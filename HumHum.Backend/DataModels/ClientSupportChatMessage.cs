using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;

namespace HumHum.Backend.DataModels
{
    public class ClientSupportChatMessage : DatabaseDocument
    {
        public ObjectId UserId { get; set; }

        [BsonIgnore]
        public ObjectId TicketId { get; set; }

        public SupportChatAccountType AccountType { get; set; }

        public string Message { get; set; }

        public MessageType MessageType { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime SendTime { get; set; }
    }
}
