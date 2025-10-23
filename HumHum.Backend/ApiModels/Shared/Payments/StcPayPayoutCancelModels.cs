using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Shared.Payments
{
    public record StcPayPayoutCancelModel
    {
        public PaymentOrderCancelRequestMessage PaymentOrderCancelRequestMessage { get; init; }
    }

    public record PaymentOrderCancelRequestMessage
    {
        public string PaymentOrderReference { get; init; }

        public string CustomerReference { get; init; }

        //public List<CancelPaymentRequestItem> Payments { get; init; }
    }

    public record CancelPaymentRequestItem
    {
        public string ItemReference { get; init; }
    }

    public record PaymentCancelResponse
    {
        public PaymentOrderCancelResponseMessage PaymentOrderCancelResponseMessage { get; init; }
    }

    public record PaymentOrderCancelResponseMessage
    {
        public string PaymentOrderReference { get; init; }

        public string CustomerReference { get; init; }

        [JsonConverter(typeof(StringEnumConverter))]
        public PaymentOrderStatus Status { get; init; }

        public string StatusDesc { get; init; }

        public List<CancelledPaymentItem> Payments { get; init; }
    }

    public record CancelledPaymentItem
    {
        public string ItemReference { get; init; }

        [JsonConverter(typeof(StringEnumConverter))]
        public PaymentInquiryStatus Status { get; init; }

        public string StatusDesc { get; init; }
    }
}
