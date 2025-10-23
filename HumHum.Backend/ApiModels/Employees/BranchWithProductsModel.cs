using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchWithProductsModel
    {
        public ObjectId Id { get; set; }

        public ObjectId StoreId { get; set; }

        public string Address { get; set; }

        public List<BranchProducts> BranchProducts { get; set; }

        public IEnumerable<StoreProducts> StoreProducts { get; set; }
    }
}
