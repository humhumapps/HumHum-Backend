using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System;

namespace HumHum.Backend.ApiModels.CITC.Orders
{
    public class CITCOrderExecuteInfo
    {
        public ObjectId Id { get; set; }

        public decimal NetAmount { get; set; }

        public DateTime? DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public CITCOrderData CITCOrderData { get; set; }
    }
}
