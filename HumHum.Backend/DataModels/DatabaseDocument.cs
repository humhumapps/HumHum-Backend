using HumHum.Backend.Interfaces;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public abstract class DatabaseDocument : IDocument
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public static List<RelatedDocument> GetRelatedDocuments()
        {
            return null;
        }
    }
}
