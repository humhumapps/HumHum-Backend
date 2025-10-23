using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Shared.Payments
{
    public record StcPayPayoutRequestModel()
    {
        public PaymentOrder PaymentOrderRequestMessage { get; init; }
    }

    public record PaymentOrder()
    {
        public string CustomerReference { get; init; }

        public string Description { get; init; }

        public string DescriptionAr { get; init; }

        public string ValueDate { get; init; }

        public List<Payment> Payments { get; init; }
    }

    public record Payment()
    {
        public string MobileNumber { get; init; }

        public string ItemReference { get; init; }

        public decimal Amount { get; init; }
    }

    public record PaymentOrderPayResponse(PaymentOrderResponseMessage PaymentOrderResponseMessage);

    public record PaymentOrderResponseMessage(string PaymentOrderReference);
}
