namespace HumHum.Backend.ApiModels.Shared.Payments
{
    public enum PaymentInquiryStatus
    {
        Created = 0,
        Ready = 1,
        CustomerInformed = 2,
        Paid = 5,
        Cancelled = 7,
        ProcessingPayment = 8,
        PaymentFailed = 9,
        FailedValidation = 11
    }
}
