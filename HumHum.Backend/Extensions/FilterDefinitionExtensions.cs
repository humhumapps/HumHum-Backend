using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class FilterDefinitionExtensions
    {
        public static string RenderDefinition<TDocument>(this FilterDefinition<TDocument> filterDefinition)
        {
            return filterDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry).ToString();
        }
    }
}
