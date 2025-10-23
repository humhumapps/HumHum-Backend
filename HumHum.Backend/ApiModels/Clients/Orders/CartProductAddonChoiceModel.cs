using MongoDB.Bson;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class CartProductAddonChoiceModel
    {
        public ObjectId Id { get; set; }

        public bool IsSelected { get; set; }
    }
}
