using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    [BsonIgnoreExtraElements]
    public class SupportTicketCountSummary
    {
        public ObjectId Id { get; set; }

        public SupportChatMessageCountSummary LastMessage { get; set; }
    }
}
