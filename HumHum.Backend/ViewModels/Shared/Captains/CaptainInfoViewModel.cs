using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    [BsonIgnoreExtraElements]
    public record CaptainInfoViewModel(ObjectId Id, string Name, LatLng Location);
}
