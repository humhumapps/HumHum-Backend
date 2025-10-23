using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class FieldDefinitionExtensions
    {
        public static string RenderField<TDocument>(this FieldDefinition<TDocument> fieldDefinition)
        {
            return fieldDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry).FieldName;
        }

        public static string RenderField<TDocument, TField>(this FieldDefinition<TDocument, TField> fieldDefinition)
        {
            return fieldDefinition.Render(BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry).FieldName;
        }
    }
}
