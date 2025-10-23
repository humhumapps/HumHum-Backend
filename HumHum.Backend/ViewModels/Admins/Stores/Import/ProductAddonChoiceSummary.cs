using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Stores.Import
{
    [BsonIgnoreExtraElements]
    public class ProductAddonChoiceSummary
    {
        public ObjectId Id { get; set; }

        public bool ActiveByDefault { get; set; }
    }
}
