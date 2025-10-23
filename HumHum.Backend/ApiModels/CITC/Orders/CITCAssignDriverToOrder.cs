namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCAssignDriverToOrder
    {
        public CITCCredential Credential { get; set; }

        public string ReferenceCode { get; set; }

        public string IdNumber { get; set; }
    }
}
