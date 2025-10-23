using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores.Import
{
    [BsonIgnoreExtraElements]
    public class ProductAddonSummary
    {
        public ObjectId Id { get; set; }

        public ProductAddonType AddonType { get; set; }

        public List<ProductAddonChoiceSummary> Choices { get; set; }
    }
}
