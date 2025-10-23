using HumHum.Backend.DataModels;
using Newtonsoft.Json;

namespace HumHum.Backend.Models
{
    public class UrwayPaymentReponse : PaymentGatewayResponse
    {
        [JsonProperty(PropertyName = "tranid")]
        public string TranId { get; set; }

        [JsonProperty(PropertyName = "trackid")]
        public string TrackId { get; set; }

        [JsonProperty(PropertyName = "result")]
        public string Result { get; set; }

        [JsonProperty(PropertyName = "responseCode")]
        public string ResponseCode { get; set; }

        [JsonProperty(PropertyName = "responseHash")]
        public string ResponseHash { get; set; }

        [JsonProperty(PropertyName = "amount")]
        public decimal? Amount { get; set; }

        [JsonProperty(PropertyName = "cardBrand")]
        public string CardBrand { get; set; }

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

        [JsonProperty(PropertyName = "payid")]
        public string PayId { get; set; }

        [JsonProperty(PropertyName = "targetUrl")]
        public string TargetUrl { get; set; }
    }
}
