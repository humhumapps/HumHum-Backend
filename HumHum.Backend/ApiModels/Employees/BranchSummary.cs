using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Employees
{
    [BsonIgnoreExtraElements]
    public class BranchSummary
    {
        public ObjectId Id { get; set; }

        public ObjectId StoreId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string Address { get; set; }

        public bool IsAvailable { get; set; }

        public StoreSummary Store { get; set; }
    }
}
