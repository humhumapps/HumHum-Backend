using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsPayments")]
    public class CaptainPayment : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "captain_payment_serial_number_unique_index";

        public ObjectId CaptainId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public CaptainPaymentType PaymentType { get; set; }

        public string OtherPaymentType { get; set; }

        [JsonIgnore]
        public string Note { get; set; }

        public PaymentDetails PaymentDetails { get; set; }

        public static string GetPaymentTypeDescription(int paymentType, string otherPaymentType)
        {
            string description;

            switch ((CaptainPaymentType)paymentType)
            {
                case CaptainPaymentType.ElectronicPaymentPayBack:
                    description = "electronicPaymentPayBack";
                    break;
                case CaptainPaymentType.OrderDiscountPayBackPayment:
                    description = "couponWalletPaymentPayBack";
                    break;
                case CaptainPaymentType.Other:
                    description = otherPaymentType;
                    break;
                case CaptainPaymentType.PlatformFeesPayment:
                    description = "platformFeesPayment";
                    break;
                default:
                    description = "-";
                    break;
            }

            return description;
        }
    }
}
