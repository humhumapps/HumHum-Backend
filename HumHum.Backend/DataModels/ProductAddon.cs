using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class ProductAddon : DatabaseDocument
    {
        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public ProductAddonType AddonType { get; set; }

        public List<ProductAddonChoice> Choices { get; set; }

        public int NumericAddonMinimum { get; set; }

        public int NumericAddonMaximum { get; set; }

        public bool IsRequired { get; set; }

        public bool IsPaid { get; set; }

        public decimal Price { get; set; }

        public bool ActiveByDefault { get; set; }

        public string ExternalId { get; set; }
    }
}
