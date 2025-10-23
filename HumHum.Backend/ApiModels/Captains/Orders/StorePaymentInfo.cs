using HumHum.Backend.ViewModels.Shared.Stores;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    [BsonIgnoreExtraElements]
    public class StorePaymentInfo
    {
        public ObjectId Id { get; set; }

        public BranchWithEmployee Branch { get; set; }

        public bool IsCashOnly { get; set; }
    }
}
