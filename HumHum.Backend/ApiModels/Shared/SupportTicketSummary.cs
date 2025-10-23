using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ApiModels.Shared
{
    [BsonIgnoreExtraElements]
    public class SupportTicketSummary
    {
        public ObjectId Id { get; set; }

        public string SerialNumber { get; set; }

        public SupportTicketCategorySummary Category { get; set; }

        public SupportTicketSubcategorySummary Subcategory { get; set; }

        public SupportTicketStatus Status { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime UpdatedAt { get; set; }
    }
}
