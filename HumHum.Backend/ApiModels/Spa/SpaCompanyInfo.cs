using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Spa
{
    [BsonIgnoreExtraElements]
    public class SpaCompanyInfo
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }
    }
}
