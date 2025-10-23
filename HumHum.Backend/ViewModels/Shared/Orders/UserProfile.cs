using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public record UserProfile(ObjectId Id, string Name, string MobileNumber, double Rating, string ProfilePhoto);
}
