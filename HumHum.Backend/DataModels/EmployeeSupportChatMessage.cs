using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    public class EmployeeSupportChatMessage : DatabaseDocument
    {
        public ObjectId UserId { get; set; }

        public SupportChatAccountType AccountType { get; set; }

        public string Message { get; set; }

        public MessageType MessageType { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime SendTime { get; set; }
    }
}
