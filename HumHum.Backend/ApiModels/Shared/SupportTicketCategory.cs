using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Shared
{
    [BsonIgnoreExtraElements]
    public class SupportTicketCategory
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
