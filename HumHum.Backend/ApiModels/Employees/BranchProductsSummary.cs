using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchProductsSummary
    {
        public ObjectId Id { get; set; }

        public string CategoryArabicName { get; set; }

        public string CategoryEnglishName { get; set; }

        public int Position { get; set; }

        public List<BranchProductSummary> Products { get; set; }

        public bool IsAvailable { get; set; }
    }
}
