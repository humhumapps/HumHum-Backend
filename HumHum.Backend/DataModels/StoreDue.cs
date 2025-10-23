using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("StoresDues")]
    public class StoreDue : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "store_due_serial_number_unique_index";

        public ObjectId StoreId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime TimeAdded { get; set; }

        public StoreDueType DueType { get; set; }

        public string OtherDueType { get; set; }

        [JsonIgnore]
        public string Note { get; set; }

        public static string GetDueTypeDescription(int dueType, string otherDueType)
        {
            string description;

            switch ((StoreDueType)dueType)
            {
                case StoreDueType.PlatformFees:
                    description = "platformFees";
                    break;
                case StoreDueType.Other:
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
