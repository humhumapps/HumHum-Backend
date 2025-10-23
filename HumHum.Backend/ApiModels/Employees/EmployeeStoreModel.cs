using MongoDB.Bson;

namespace HumHum.Backend.ApiModels.Employees
{
    public class EmployeeStoreModel
    {
        public ObjectId Id { get; set; }

        public ObjectId StoreId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public decimal? Wallet { get; set; }
    }
}
