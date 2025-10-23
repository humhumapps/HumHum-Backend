using HumHum.Backend.Misc;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.DataModels
{
    [JsonConverter(typeof(PaymentDetailsConverter))]
    public class PaymentDetails
    {
        public PaymentMethod? PaymentMethod { get; set; }

        public PaymentGateway PaymentGateway { get; set; }

        public PaymentGatewayResponse PaymentGatewayResponse { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PaymentTime { get; set; }

        public ApiRawResponse PaymentApiResponse { get; set; }

        public ApiRawResponse PaymentInquiryApiResponse { get; set; }

        public ApiRawResponse PaymentCancellationApiResponse { get; set; }
    }
}
