using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class Product : DatabaseDocument
    {
        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public int? Calories { get; set; }

        public decimal Price { get; set; }

        public Discount Discount { get; set; }

        public List<ProductAddon> Addons { get; set; }

        public bool IsAvailable { get; set; }

        public int Position { get; set; }

        public string Image { get; set; }

        public StoreWorkSchedule WorkSchedule { get; set; }

        public string ExternalId { get; set; }
    }
}
