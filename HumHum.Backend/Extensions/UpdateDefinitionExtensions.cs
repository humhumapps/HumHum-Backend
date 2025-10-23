using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class UpdateDefinitionExtensions
    {
        public static string RenderDefinition<TDocument>(this UpdateDefinition<TDocument> updateDefinition)
        {
            return updateDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry).ToString();
        }
    }
}
