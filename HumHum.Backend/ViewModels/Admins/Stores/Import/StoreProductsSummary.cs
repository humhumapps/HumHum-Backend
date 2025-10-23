using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores.Import
{
    [BsonIgnoreExtraElements]
    public class StoreProductsSummary
    {
        public ObjectId Id { get; set; }

        public List<ProductSummary> Products { get; set; }
    }
}
