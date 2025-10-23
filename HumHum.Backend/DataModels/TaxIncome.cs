using HumHum.Backend.Attributes;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("TaxesIncomes")]
    public class TaxIncome : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "tax_income_serial_number_unique_index";

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public string Note { get; set; }
    }
}
