using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace HumHum.Backend.Misc
{
    public class GeoJsonPointConverter : JsonConverter<GeoJsonPoint<GeoJson2DGeographicCoordinates>>
    {
        public override GeoJsonPoint<GeoJson2DGeographicCoordinates> ReadJson(JsonReader reader, Type objectType, GeoJsonPoint<GeoJson2DGeographicCoordinates> existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JArray json = JArray.Load(reader);

            double[] data = json.ToObject<double[]>();

            return data != null ? new GeoJsonPoint<GeoJson2DGeographicCoordinates>
                (new GeoJson2DGeographicCoordinates(longitude: data[1], latitude: data[0])) : null;
        }

        public override void WriteJson(JsonWriter writer, GeoJsonPoint<GeoJson2DGeographicCoordinates> value, JsonSerializer serializer)
        {
            double[] data = value != null ? new double[] { value.Coordinates.Latitude, value.Coordinates.Longitude } : null;

            serializer.Serialize(writer, data, typeof(double[]));
        }
    }
}
