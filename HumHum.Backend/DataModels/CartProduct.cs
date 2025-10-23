using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class CartProduct : DatabaseDocument
    {
        public ObjectId ProductId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public int? Calories { get; set; }

        public decimal Price { get; set; }

        public Discount Discount { get; set; }

        public List<CartProductAddon> Addons { get; set; }

        public string Image { get; set; }

        public StoreWorkSchedule WorkSchedule { get; set; }

        public decimal ItemTotalPrice { get; set; }

        public int Count { get; set; }

        public decimal TotalPrice { get; set; }

        public decimal TotalDiscount { get; set; }

        public decimal NetAmount { get; set; }

        public string Note { get; set; }

        public string ExternalId { get; set; }
    }
}
