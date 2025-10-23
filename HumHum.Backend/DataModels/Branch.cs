using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Branches")]
    public class Branch : DatabaseDocument
    {
        public const string ExternalBranchIdUniqueIndex = "branch_external_id_unique_index";

        public ObjectId StoreId { get; set; }

        public ObjectId? CityId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public EssalyVendor EssalyVendor { get; set; }

        public string Address { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public WorkSchedule WorkSchedule { get; set; }

        public bool IsAvailable { get; set; }

        public List<BranchProducts> BranchProducts { get; set; }

        public BranchOrdersReceivingPlatform OrdersReceivingPlatform { get; set; }

        public string ExternalBranchId { get; set; }
    }
}
