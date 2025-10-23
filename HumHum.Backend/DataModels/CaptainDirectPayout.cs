using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsDirectPayouts")]
    public class CaptainDirectPayout : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "captain_direct_payout_serial_number_unique_index";

        public ObjectId CaptainId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public string Note { get; set; }

        public PaymentDetails PaymentDetails { get; set; }
    }
}
