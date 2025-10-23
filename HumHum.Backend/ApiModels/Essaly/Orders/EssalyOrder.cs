using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Essaly.Orders
{
    [BsonIgnoreExtraElements]
    public class EssalyOrder
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public EssalyOrderClientData Client { get; set; }

        public ObjectId BranchId { get; set; }

        public EssalyOrderBranchData Branch { get; set; }

        public string SerialNumber { get; set; }

        public List<CartProduct> Cart { get; set; }

        public decimal ProductsPrice { get; set; }

        public DateTime? AcceptanceTime { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class EssalyOrderClientData
    {
        public ObjectId Id { get; set; }

        public int? EssalyCustomerId { get; set; }

        public DeviceType DeviceType { get; set; }

        public string Language { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class EssalyOrderBranchData
    {
        public ObjectId Id { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public EssalyVendor EssalyVendor { get; set; }
    }
}
