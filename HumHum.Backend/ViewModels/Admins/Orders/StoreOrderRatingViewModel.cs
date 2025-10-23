using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Orders
{
    [BsonIgnoreExtraElements]
    public class StoreOrderRatingViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId CaptainId { get; set; }

        public ObjectId OrderId { get; set; }

        public ObjectId StoreId { get; set; }

        public StoreDataViewModel Store { get; set; }

        public ObjectId ClientId { get; set; }

        public UserInfo Client { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
