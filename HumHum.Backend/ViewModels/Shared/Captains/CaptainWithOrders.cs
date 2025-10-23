using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainWithOrders
    {
        public ObjectId Id { get; set; }

        public AccountStatus AccountStatus { get; set; }

        public List<ObjectId> CurrentOrders { get; set; }

        public List<CaptainOrder> Orders { get; set; }
    }
}
