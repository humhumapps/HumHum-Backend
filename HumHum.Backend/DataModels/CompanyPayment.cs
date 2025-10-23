using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CompaniesPayments")]
    public class CompanyPayment : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "company_payment_serial_number_unique_index";

        public ObjectId CompanyId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public CompanyPaymentType PaymentType { get; set; }

        public string OtherPaymentType { get; set; }

        public string Note { get; set; }

        public static string GetPaymentTypeDescription(int paymentType, string otherPaymentType)
        {
            string description;

            switch ((CompanyPaymentType)paymentType)
            {
                case CompanyPaymentType.CommissionOnDelivery:
                    description = "commissionOnDelivery";
                    break;
                case CompanyPaymentType.Other:
                    description = otherPaymentType;
                    break;
                default:
                    description = "-";
                    break;
            }

            return description;
        }
    }
}
