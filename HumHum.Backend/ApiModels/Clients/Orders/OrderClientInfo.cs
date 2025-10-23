using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderClientInfo
    {
        public ObjectId Id { get; set; }

        public AccountNotificationInfo Client { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public BranchOrdersReceivingPlatform OrdersReceivingPlatform { get; set; }

        public DateTime? ArrivedAtStoreTime { get; set; }
    }
}
