namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCOrderExecutionData
    {
        public string ReferenceCode { get; set; }

        public string ExecutionTime { get; set; }

        public string PaymentMethodId { get; set; }

        public decimal Price { get; set; }
    }
}
