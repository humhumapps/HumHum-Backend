using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class PipelineStageDefinitionExtensions
    {
        public static BsonDocument RenderDefinition<TInput, TOutput>(this PipelineStageDefinition<TInput, TOutput> pipelineDefinition)
        {
            return pipelineDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TInput>(),
                BsonSerializer.SerializerRegistry).Document;
        }
    }
}
