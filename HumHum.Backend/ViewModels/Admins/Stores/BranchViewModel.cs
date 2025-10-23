using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    [BsonIgnoreExtraElements]
    public class BranchViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId? CityId { get; set; }

        public City City { get; set; }

        public EmployeeViewModel Employee { get; set; }

        public EssalyVendor EssalyVendor { get; set; }

        public string Address { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public WorkSchedule WorkSchedule { get; set; }

        public List<ObjectIdViewModel> Orders { get; set; }

        public bool IsAvailable { get; set; }

        public BranchOrdersReceivingPlatform OrdersReceivingPlatform { get; set; }

        public string ExternalBranchId { get; set; }
    }
}
