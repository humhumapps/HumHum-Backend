using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared
{
    [BsonIgnoreExtraElements]
    public class UserInfo
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string ProfilePhoto { get; set; }
    }
}
