namespace HumHum.Backend.ApiModels.Shared.Payments
{
    public enum PaymentOrderStatus
    {
        Created = 0,
        Ready = 1,
        Processed = 2,
        Cancelled = 3,
        Processing = 8
    }
}
