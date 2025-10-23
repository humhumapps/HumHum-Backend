using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.TechnicalSupport
{
    [BsonIgnoreExtraElements]
    public class SupportChatViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId CaptainId { get; set; }

        public string SerialNumber { get; set; }

        public SupportTicketCategoryViewModel Category { get; set; }

        public SupportTicketCategoryViewModel Subcategory { get; set; }

        public SupportTicketStatus Status { get; set; }

        public List<SupportChatMessageViewModel> Messages { get; set; }

        public UserInfo User { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record SupportTicketCategoryViewModel(ObjectId Id, string ArabicName, string EnglishName);

    [BsonIgnoreExtraElements]
    public record SupportChatMessageViewModel(ObjectId Id, ObjectId UserId, SupportChatAccountType AccountType,
        string Message, MessageType MessageType, DateTime SendTime);
}
