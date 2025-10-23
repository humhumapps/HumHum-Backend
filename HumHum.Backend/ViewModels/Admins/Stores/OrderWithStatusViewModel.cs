using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    [BsonIgnoreExtraElements]
    public class OrderWithStatusViewModel
    {
        public ObjectId Id { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
