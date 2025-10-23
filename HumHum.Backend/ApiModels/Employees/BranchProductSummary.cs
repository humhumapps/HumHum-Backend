using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchProductSummary
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public decimal Price { get; set; }

        public Discount Discount { get; set; }

        public List<ProductAddon> Addons { get; set; }

        public int Position { get; set; }

        public bool IsAvailable { get; set; }
    }
}
