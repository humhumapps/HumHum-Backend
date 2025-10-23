using MongoDB.Driver.GeoJsonObjectModel;

namespace HumHum.Backend.DataModels
{
    public class SavedAddress : DatabaseDocument
    {
        public AddressType AddressType { get; set; }

        public string OtherAddressType { get; set; }

        public string Address { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public string Description { get; set; }
    }
}
