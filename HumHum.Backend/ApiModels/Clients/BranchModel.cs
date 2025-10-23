using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients
{
    [BsonIgnoreExtraElements]
    public class BranchModel
    {
        public ObjectId Id { get; set; }

        public ObjectId? CityId { get; set; }

        public ObjectId StoreId { get; set; }

        public StoreModel Store { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public bool IsSpecialStore { get; set; }

        public string Address { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public bool IsBranchOpen { get; set; }

        [JsonIgnore]
        [BsonElement("WorkSchedule")]
        public WorkSchedule WeekWorkSchedule { get; set; }

        [BsonIgnore]
        public StoreWorkSchedule WorkSchedule { get; set; }

        public bool IsAvailable { get; set; }

        public double Distance { get; set; }

        public List<string> MenusImages { get; set; }

        [JsonIgnore]
        public List<OfferSummary> CandidatesOffers { get; set; }

        public OfferSummary Offer { get; set; }

        public List<BranchProducts> BranchProducts { get; set; }

        [JsonIgnore]
        public BranchOrdersReceivingPlatform OrdersReceivingPlatform { get; set; }

        [JsonIgnore]
        public string ExternalBranchId { get; set; }
    }
}
