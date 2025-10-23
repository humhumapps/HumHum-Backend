using HumHum.Backend.DataModels;
using MongoDB.Bson;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class ShowProductAddonViewModel
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public ProductAddonType AddonType { get; set; }

        public bool IsPaid { get; set; }

        public decimal Price { get; set; }
    }
}
