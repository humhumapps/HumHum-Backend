using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientsPayments")]
    public class ClientPayment : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "client_payment_serial_number_unique_index";

        public ObjectId ClientId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public ClientPaymentType PaymentType { get; set; }

        public string OtherPaymentType { get; set; }

        [JsonIgnore]
        public string Note { get; set; }

        public PaymentGateway PaymentGateway { get; set; }

        public object PaymentDetails { get; set; }

        public static string GetPaymentTypeDescription(int paymentType, string otherPaymentType)
        {
            string description;

            switch ((ClientPaymentType)paymentType)
            {
                case ClientPaymentType.CashbackCoupon:
                    description = "cashbackCoupon";
                    break;
                case ClientPaymentType.Other:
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
