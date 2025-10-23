namespace HumHum.Backend.Models
{
    public class UrwayPaymentConfig
    {
        public string RequestUrl { get; set; }

        public string MerchantKey { get; set; }

        public string TerminalId { get; set; }

        public string TerminalPassword { get; set; }

        public string BillingEmail { get; set; }

        public string DefalutIpAddress { get; set; }
    }
}
