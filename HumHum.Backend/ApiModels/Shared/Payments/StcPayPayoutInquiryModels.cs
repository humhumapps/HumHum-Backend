using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Shared.Payments
{
    public record StcPayPayoutInquiryModel
    {
        public PaymentOrderInquiryRequestMessage PaymentOrderInquiryRequestMessage { get; init; }
    }

    public record PaymentOrderInquiryRequestMessage()
    {
        public string PaymentOrderReference { get; init; }

        public string CustomerReference { get; init; }

        //public string ItemReference { get; init; }
    }

    public record PaymentInquiryResponse()
    {
        public PaymentOrderInquiryResponseMessage PaymentOrderInquiryResponseMessage { get; init; }
    }

    public record PaymentOrderInquiryResponseMessage()
    {
        public string PaymentOrderReference { get; init; }

        public string CustomerReference { get; init; }

        public string Description { get; init; }

        public string ValueDate { get; init; }

        [JsonConverter(typeof(StringEnumConverter))]
        public PaymentOrderStatus Status { get; init; }

        public string StatusDesc { get; init; }

        public List<PaymentInquiry> Payments { get; init; }
    }

    public record PaymentInquiry()
    {
        public string MobileNumber { get; init; }

        public string PaymentReference { get; init; }

        public string PostingDate { get; init; }

        public decimal Amount { get; init; }

        [JsonConverter(typeof(StringEnumConverter))]
        public PaymentInquiryStatus Status { get; init; }

        public string StatusDesc { get; init; }
    }
}
