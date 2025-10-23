using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients
{
    [BsonIgnoreExtraElements]
    public class StoreModel
    {
        public ObjectId Id { get; set; }

        public List<ObjectId> Categories { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public double Rating { get; set; }

        public string Image { get; set; }

        [JsonIgnore]
        public bool IsActive { get; set; }

        [JsonIgnore]
        public bool IsCashOnly { get; set; }

        [JsonIgnore]
        public int? TopListPosition { get; set; }
    }
}
