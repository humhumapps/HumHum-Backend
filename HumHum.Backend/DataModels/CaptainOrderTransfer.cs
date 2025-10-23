using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    public class CaptainOrderTransfer : DatabaseDocument
    {
        public ObjectId CaptainId { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime TransferTime { get; set; }
    }
}
