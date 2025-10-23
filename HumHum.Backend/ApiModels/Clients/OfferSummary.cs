using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HumHum.Backend.ApiModels.Clients
{
    [BsonIgnoreExtraElements]
    public class OfferSummary
    {
        public ObjectId Id { get; set; }

        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        [JsonIgnore]
        public int? RemainingUsage { get; set; }

        [JsonIgnore]
        public DateTime? OfferStartTime { get; set; }

        [JsonIgnore]
        public DateTime? OfferEndTime { get; set; }

        [JsonIgnore]
        public DateTime? BeginningDate { get; set; }

        [JsonIgnore]
        public DateTime? ExpirationDate { get; set; }

        [JsonIgnore]
        public List<ObjectId> TargetClients { get; set; }

        [JsonIgnore]
        public int? ClientDailyLimit { get; set; }

        [JsonIgnore]
        public bool IsActive { get; set; }

        [JsonIgnore]
        public int Position { get; set; }
    }
}
