using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;

namespace HumHum.Backend.Misc
{
    public class GeoJsonPolygonConverter : JsonConverter<GeoJsonPolygon<GeoJson2DGeographicCoordinates>>
    {
        public override GeoJsonPolygon<GeoJson2DGeographicCoordinates> ReadJson(JsonReader reader, Type objectType, GeoJsonPolygon<GeoJson2DGeographicCoordinates> existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JArray json = JArray.Load(reader);

            double[][] data = json.ToObject<double[][]>();

            if (data == null)
            {
                return null;
            }

            GeoJson2DGeographicCoordinates[] coordinates = Array.ConvertAll(data, coordinates => new GeoJson2DGeographicCoordinates(latitude: coordinates[0], longitude: coordinates[1]));

            return GeoJson.Polygon(coordinates);
        }

        public override void WriteJson(JsonWriter writer, GeoJsonPolygon<GeoJson2DGeographicCoordinates> value, JsonSerializer serializer)
        {
            if (value == null)
            {
                serializer.Serialize(writer, null, typeof(double[][]));

                return;
            }

            double[][] data = value.Coordinates.Exterior.Positions.Select((position) => new double[] { position.Latitude, position.Longitude }).ToArray();

            serializer.Serialize(writer, data, typeof(double[][]));
        }
    }
}
