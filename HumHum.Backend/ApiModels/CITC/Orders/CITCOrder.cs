using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCOrder
    {
        public string OrderNumber { get; set; }

        public string AuthorityId { get; set; }

        public string DeliveryTime { get; set; }

        public string RegionId { get; set; }

        public string CityId { get; set; }

        public string Coordinates { get; set; }

        [JsonProperty("storetName")]
        public string StoreName { get; set; }

        public string StoreLocation { get; set; }

        public string CategoryId { get; set; }

        public string OrderDate { get; set; }
    }
}
