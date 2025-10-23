using MongoDB.Bson;

namespace HumHum.Backend.Models
{
    public class DataPayload
    {
        public string Event { get; set; }

        public object Data { get; set; }

        public string Link { get; set; }

        public ObjectId? Uid { get; set; }
    }
}
