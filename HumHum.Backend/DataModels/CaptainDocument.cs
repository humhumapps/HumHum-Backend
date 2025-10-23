using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsDocuments")]
    public class CaptainDocument : DatabaseDocument
    {
        public ObjectId CategoryId { get; set; }

        public string DocumentFileName { get; set; }

        public string DocumentFileUrl { get; set; }
    }
}
