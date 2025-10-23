using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Shared
{
    public class OrderPaginationItem : PaginationItem
    {
        [JsonProperty(PropertyName = "text")]
        [BsonElement("SerialNumber")]
        public new string Text { get; set; }
    }
}
