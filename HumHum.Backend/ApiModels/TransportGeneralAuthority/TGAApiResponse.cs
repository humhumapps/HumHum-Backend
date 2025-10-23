namespace HumHum.Backend.ApiModels.TransportGeneralAuthority
{
    public class TGAApiResponse
    {
        public bool Success { get; set; }

        public string ResultCode { get; set; }

        public TGAApiResult Result { get; set; }
    }
}
