using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class CartProductAddonModel
    {
        public ObjectId Id { get; set; }

        public bool IsSelected { get; set; }

        public List<CartProductAddonChoiceModel> Choices { get; set; }

        public int Count { get; set; }
    }
}
