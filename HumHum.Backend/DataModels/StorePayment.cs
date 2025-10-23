using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("StoresPayments")]
    public class StorePayment : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "store_payment_serial_number_unique_index";

        public ObjectId StoreId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public StorePaymentType PaymentType { get; set; }

        public string OtherPaymentType { get; set; }

        public string Note { get; set; }

        public static string GetPaymentTypeDescription(int paymentType, string otherPaymentType)
        {
            string description;

            switch ((StorePaymentType)paymentType)
            {
                case StorePaymentType.PlatformFeesPayment:
                    description = "platformFeesPayment";
                    break;
                case StorePaymentType.Other:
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
