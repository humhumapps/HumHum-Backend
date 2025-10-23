using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;

namespace HumHum.Backend.ApiModels.Clients
{
    [BsonIgnoreExtraElements]
    public class CityServiceZone
    {
        public ObjectId Id { get; set; }

        public GeoJsonPolygon<GeoJson2DGeographicCoordinates> ServiceZone { get; set; }
    }
}
