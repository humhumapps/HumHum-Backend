using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Shared
{
    public class UserPaginationItem : PaginationItem
    {
        [JsonProperty(PropertyName = "text")]
        [BsonElement("Name")]
        public new string Text { get; set; }
    }
}
