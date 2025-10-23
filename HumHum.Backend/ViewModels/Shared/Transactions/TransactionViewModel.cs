using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.ViewModels.Shared.Transactions
{
    public class TransactionViewModel
    {
        public ObjectId Id { get; set; }

        public TransactionType TransactionType { get; set; }

        [JsonIgnore]
        public ObjectId? OrderId { get; set; }

        [JsonIgnore]
        public string OrderSerialNumber { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime TimeAdded { get; set; }

        public int OriginalTransactionType { get; set; }

        public string OriginalOtherTransactionType { get; set; }

        public string TypeDescription { get; set; }

        [JsonIgnore]
        public string Note { get; set; }
    }
}
