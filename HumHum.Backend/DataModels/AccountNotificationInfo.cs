using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.DataModels
{
    [BsonIgnoreExtraElements]
    public class AccountNotificationInfo
    {
        public ObjectId Id { get; set; }

        public string Token { get; set; }

        public ObjectId? Uid { get; set; }

        public string Language { get; set; }

        public bool EnableNotifications { get; set; }
    }
}
