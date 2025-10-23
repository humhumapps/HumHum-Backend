using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Employees
{
    [BsonIgnoreExtraElements]
    public class EmployeeBranch
    {
        public ObjectId Id { get; set; }

        public ObjectId StoreId { get; set; }

        public ObjectId? CityId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string Address { get; set; }
    }
}
