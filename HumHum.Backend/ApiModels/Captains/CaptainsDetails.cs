using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainsDetails
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }

        public string LicensePlateLetters { get; set; }

        public string LicensePlateNumbers { get; set; }

        public VehicleBrandData VehicleBrandData { get; set; }
    }
}
