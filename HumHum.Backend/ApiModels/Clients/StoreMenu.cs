using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients
{
    public class StoreMenu
    {
        public ObjectId Id { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public List<string> MenuImages { get; set; }

        public double Rating { get; set; }
    }
}
