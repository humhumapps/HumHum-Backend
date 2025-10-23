namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCExecuteOrder
    {
        public CITCCredential Credential { get; set; }

        public CITCOrderExecutionData OrderExecutionData { get; set; }
    }
}
