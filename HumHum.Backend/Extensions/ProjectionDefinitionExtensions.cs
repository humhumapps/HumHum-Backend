using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class ProjectionDefinitionExtensions
    {
        public static string RenderDefinition<TDocument, TProjection>(this ProjectionDefinition<TDocument, TProjection> projectionDefinition)
        {
            return projectionDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry).ToString();
        }
    }
}
