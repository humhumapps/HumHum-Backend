using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Shared
{
    [BsonIgnoreExtraElements]
    public class UserDetails
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }
    }
}
