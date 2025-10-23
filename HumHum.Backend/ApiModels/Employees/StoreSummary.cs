using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Employees
{
    [BsonIgnoreExtraElements]
    public class StoreSummary
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string Image { get; set; }
    }
}
