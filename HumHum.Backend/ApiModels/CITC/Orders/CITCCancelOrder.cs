namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCCancelOrder
    {
        public CITCCredential Credential { get; set; }

        public string ReferenceCode { get; set; }

        public string CancelationReasonId { get; set; }
    }
}
