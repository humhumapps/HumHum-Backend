using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Shared.Transactions
{
    [BsonIgnoreExtraElements]
    public class TransactionsSummary
    {
        public decimal PaymentsSum { get; set; }

        public decimal DuesSum { get; set; }

        public decimal NetProfit => Math.Round(PaymentsSum - DuesSum, 2, MidpointRounding.AwayFromZero);
    }
}
