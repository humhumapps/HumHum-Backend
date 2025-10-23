using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores.Import
{
    [BsonIgnoreExtraElements]
    public class ProductSummary
    {
        public ObjectId Id { get; set; }

        public List<ProductAddonSummary> Addons { get; set; }
    }
}
