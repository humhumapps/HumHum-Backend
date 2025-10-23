using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("OrdersChats")]
    public class OrderChat : DatabaseDocument
    {
        public const string OrderIdUniqueIndex = "order_chat_order_id_unique_index";

        public ObjectId OrderId { get; set; }

        public ObjectId ClientId { get; set; }

        public ObjectId CaptainId { get; set; }

        public List<OrderChatMessage> Messages { get; set; }
    }
}
