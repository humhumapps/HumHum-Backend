using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderInfoViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public ObjectId? CaptainId { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
