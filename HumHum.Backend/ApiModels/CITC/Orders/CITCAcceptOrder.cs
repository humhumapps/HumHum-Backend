namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCAcceptOrder
    {
        public CITCCredential Credential { get; set; }

        public string ReferenceCode { get; set; }

        public string AcceptanceDateTime { get; set; }
    }
}
