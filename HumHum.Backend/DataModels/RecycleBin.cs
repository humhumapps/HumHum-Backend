using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("RecycleBin")]
    public class RecycleBin : DatabaseDocument
    {
        public const string ClientType = "client";
        public const string CaptainType = "captain";
        public const string EmployeeType = "employee";

        public ObjectId DeletedDocumentId { get; set; }

        public BsonDocument DeletedDocument { get; set; }

        public string DocumentType { get; set; }

        public DeletionReason DeletionReason { get; set; }

        public DateTime DeletionTime { get; set; }
    }
}
