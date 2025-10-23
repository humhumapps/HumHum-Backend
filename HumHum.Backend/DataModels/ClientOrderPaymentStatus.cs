namespace HumHum.Backend.DataModels
{
    public enum ClientOrderPaymentStatus
    {
        DidNotPay,
        CashPayment,
        ElectronicPayment,
        StartedRefunding,
        RefundedSuccessfully,
        RefundFailed
    }
}
