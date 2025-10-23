using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class CartProductModel
    {
        public ObjectId ProductId { get; set; }

        public List<CartProductAddonModel> Addons { get; set; }

        public int Count { get; set; }

        public string Note { get; set; }
    }
}
