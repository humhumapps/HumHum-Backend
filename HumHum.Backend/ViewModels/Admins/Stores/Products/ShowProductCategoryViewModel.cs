using MongoDB.Bson;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class ShowProductCategoryViewModel
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }

        public bool IsAvailable { get; set; }
    }
}
