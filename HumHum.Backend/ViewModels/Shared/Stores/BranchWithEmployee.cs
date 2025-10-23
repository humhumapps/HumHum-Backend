using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Stores
{
    [BsonIgnoreExtraElements]
    public class BranchWithEmployee
    {
        public ObjectId Id { get; set; }

        public ObjectId? EmployeeId { get; set; }
    }
}
