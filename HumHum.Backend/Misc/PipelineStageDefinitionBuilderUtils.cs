using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class PipelineStageDefinitionBuilderUtils
    {
        public static PipelineStageDefinition<TInput, TOutput> GeoNear<TInput, TOutput>(GeoNearOptions options)
        {
            BsonDocument stageDocument = new BsonDocument { { "$geoNear", options.ToBsonDocument() } };

            return new BsonDocumentPipelineStageDefinition<TInput, TOutput>(stageDocument);
        }
    }

    public class GeoNearOptions
    {
        public Coordinates2D near { get; set; }

        public string distanceField { get; set; }

        public bool spherical { get; set; }

        [BsonIgnoreIfNull] public int? limit { get; set; }

        [BsonIgnoreIfNull] public double? maxDistance { get; set; }

        [BsonIgnoreIfNull] public BsonDocument query { get; set; }

        [BsonIgnoreIfNull] public double? distanceMultiplier { get; set; }

        [BsonIgnoreIfNull] public string includeLocs { get; set; }

        [BsonIgnoreIfNull] public double? minDistance { get; set; }

        [BsonIgnoreIfNull] public string key { get; set; }
    }

    public class Coordinates2D
    {
        [BsonElement("type")]
        public string Type { get; set; }

        [BsonElement("coordinates")]
        public double[] Coordinates { get; set; }
    }
}
