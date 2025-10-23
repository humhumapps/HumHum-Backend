using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public class CompanyInfoViewModel
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }
    }
}
