using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.CITC.Orders
{
    [BsonIgnoreExtraElements]
    public class CITCOrderAssignInfo
    {
        public ObjectId Id { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public CITCOrderData CITCOrderData { get; set; }

        public CITCOrderAssignCaptainInfo Captain { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class CITCOrderAssignCaptainInfo
    {
        public ObjectId Id { get; set; }

        public string IdNumber { get; set; }
    }
}
