using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    [BsonIgnoreExtraElements]
    public class SupportChatMessageCountSummary
    {
        public ObjectId Id { get; set; }

        public SupportChatAccountType AccountType { get; set; }
    }
}
