using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Shared
{
    public class PaginationModel
    {
        [JsonProperty(PropertyName = "results")]
        public IEnumerable<PaginationItem> Results { get; set; }

        [JsonProperty(PropertyName = "pagination")]
        public Dictionary<string, bool> Pagination { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class PaginationItem
    {
        [JsonProperty(PropertyName = "id")]
        public ObjectId Id { get; set; }

        [JsonProperty(PropertyName = "text")]
        public string Text { get; set; }
    }
}
