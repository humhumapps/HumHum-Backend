using MongoDB.Bson;
using System;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class TaxTransactionViewModel
    {
        public ObjectId Id { get; set; }

        public string Store { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        public DateTime PaymentTime { get; set; }

        public TaxTransactionType TransactionType { get; set; }

        public string Note { get; set; }
    }
}
