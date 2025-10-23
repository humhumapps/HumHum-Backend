using HumHum.Backend.DataModels;
using MongoDB.Bson;

namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCCancelOrderInfo
    {
        public ObjectId Id { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public CITCOrderData CITCOrderData { get; set; }
    }
}
