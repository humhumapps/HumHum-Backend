using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    [BsonIgnoreExtraElements]
    public class StoreDataViewModel
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }
    }
}
