using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    [BsonIgnoreExtraElements]
    public class StoresReportItem
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public int OrdersCount { get; set; }

        public decimal TotalPayments { get; set; }

        public decimal TotalDues { get; set; }

        public decimal NetAmount { get; set; }
    }
}
