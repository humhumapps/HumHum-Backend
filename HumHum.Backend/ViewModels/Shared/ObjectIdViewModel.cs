using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared
{
    [BsonIgnoreExtraElements]
    public record ObjectIdViewModel(ObjectId Id);
}
