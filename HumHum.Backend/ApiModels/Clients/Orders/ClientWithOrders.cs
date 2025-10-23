using HumHum.Backend.DataModels;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    [BsonIgnoreExtraElements]
    public class ClientWithOrders : Client
    {
        public List<OrderWithOffer> Orders { get; set; }
    }
}
