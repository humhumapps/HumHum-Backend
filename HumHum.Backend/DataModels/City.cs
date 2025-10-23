using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Cities")]
    public class City : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "city_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "city_english_name_unique_index";

        public string CITCRegionId { get; set; }

        public string CITCCityId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public ServiceStatus ServiceStatus { get; set; }

        public GeoJsonPolygon<GeoJson2DGeographicCoordinates> ServiceZone { get; set; }

        public List<ObjectId> TargetStores { get; set; }
    }
}
