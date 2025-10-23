using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchWithProductsSummary
    {
        public ObjectId Id { get; set; }

        public ObjectId StoreId { get; set; }

        public StoreSummary Store { get; set; }

        public string Address { get; set; }

        public List<BranchProductsSummary> Products { get; set; }
    }
}
