using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderRatingViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId CaptainId { get; set; }

        public ObjectId OrderId { get; set; }

        public ObjectId ClientId { get; set; }

        public UserInfo Client { get; set; }

        public UserInfo Captain { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
