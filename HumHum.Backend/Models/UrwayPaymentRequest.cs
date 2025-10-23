using Newtonsoft.Json;

namespace HumHum.Backend.Models
{
    public class UrwayPaymentRequest
    {
        public const string PurchaseAction = "1";
        public const string RefundAction = "2";
        public const string AuthorizationAction = "4";
        public const string Capture = "5";
        public const string VoidAuthorizationAction = "9";
        public const string TransactionInquiry = "10";

        [JsonProperty(PropertyName = "trackid")]
        public string TrackId { get; set; }

        [JsonProperty(PropertyName = "transid")]
        public string TransId { get; set; }

        [JsonProperty(PropertyName = "terminalId")]
        public string TerminalId { get; set; }

        [JsonProperty(PropertyName = "password")]
        public string Password { get; set; }

        [JsonProperty(PropertyName = "action")]
        public string Action { get; set; }

        [JsonProperty(PropertyName = "merchantIp")]
        public string MerchantIp { get; set; }

        [JsonProperty(PropertyName = "country")]
        public string Country { get; set; }

        [JsonProperty(PropertyName = "currency")]
        public string Currency { get; set; }

        [JsonProperty(PropertyName = "amount")]
        public string Amount { get; set; }

        [JsonProperty(PropertyName = "requestHash")]
        public string RequestHash { get; set; }

        [JsonProperty(PropertyName = "customerEmail")]
        public string CustomerEmail { get; set; }

        [JsonProperty(PropertyName = "udf1")]
        public string Udf1 { get; set; }

        [JsonProperty(PropertyName = "udf2")]
        public string Udf2 { get; set; }

        [JsonProperty(PropertyName = "udf3")]
        public string Udf3 { get; set; }

        [JsonProperty(PropertyName = "udf4")]
        public string Udf4 { get; set; }

        [JsonProperty(PropertyName = "udf5")]
        public string Udf5 { get; set; }
    }
}
