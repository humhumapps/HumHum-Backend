using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsDues")]
    public class CaptainDue : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "captain_due_serial_number_unique_index";

        public ObjectId CaptainId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime TimeAdded { get; set; }

        public CaptainDueType DueType { get; set; }

        public string OtherDueType { get; set; }

        [JsonIgnore]
        public string Note { get; set; }

        public static string GetDueTypeDescription(int dueType, string otherDueType)
        {
            string description;

            switch ((CaptainDueType)dueType)
            {
                case CaptainDueType.PlatformFees:
                    description = "platformFees";
                    break;
                case CaptainDueType.PaidDues:
                    description = "paidDues";
                    break;
                case CaptainDueType.Other:
                    description = otherDueType;
                    break;
                default:
                    description = "-";
                    break;
            }

            return description;
        }
    }
}
