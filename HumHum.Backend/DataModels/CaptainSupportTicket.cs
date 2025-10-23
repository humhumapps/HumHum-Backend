using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsSupportTickets")]
    public class CaptainSupportTicket : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "captain_support_ticket_serial_number_unique_index";

        public ObjectId CaptainId { get; set; }

        public string SerialNumber { get; set; }

        public SupportTicketCategorySummary Category { get; set; }

        public SupportTicketSubcategorySummary Subcategory { get; set; }

        public SupportTicketStatus Status { get; set; }

        public List<CaptainSupportChatMessage> Messages { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime UpdatedAt { get; set; }
    }
}
