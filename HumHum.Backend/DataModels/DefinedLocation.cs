using MongoDB.Driver.GeoJsonObjectModel;

namespace HumHum.Backend.DataModels
{
    public class DefinedLocation
    {
        public string PlaceId { get; set; }

        public string Name { get; set; }

        public string Address { get; set; }

        public string Image { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }
    }
}
