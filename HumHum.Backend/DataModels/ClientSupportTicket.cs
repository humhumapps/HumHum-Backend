using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientsSupportTickets")]
    public class ClientSupportTicket : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "client_support_ticket_serial_number_unique_index";

        public ObjectId ClientId { get; set; }

        public string SerialNumber { get; set; }

        public SupportTicketCategorySummary Category { get; set; }

        public SupportTicketSubcategorySummary Subcategory { get; set; }

        public SupportTicketStatus Status { get; set; }

        public List<ClientSupportChatMessage> Messages { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime UpdatedAt { get; set; }
    }
}
