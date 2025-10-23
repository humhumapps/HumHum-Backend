using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Serializers;
using System.Collections.Generic;

namespace HumHum.Backend.Interfaces
{
    [BsonSerializer(typeof(ImpliedImplementationInterfaceSerializer<IDocument, DatabaseDocument>))]
    public interface IDocument
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public static List<RelatedDocument> GetRelatedDocuments()
        {
            return null;
        }
    }
}
