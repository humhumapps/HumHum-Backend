using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    [BsonIgnoreExtraElements]
    public class TaxesTransactionsSummary
    {
        public decimal TotalIncomes { get; set; }

        public decimal TotalExpenses { get; set; }

        [BsonIgnore]
        public decimal NetAmount => TotalIncomes - TotalExpenses;
    }
}
