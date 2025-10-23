using HumHum.Backend.ApiModels.Clients.Orders;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class CartProductAddon : DatabaseDocument
    {
        public CartProductAddon()
        {

        }

        public CartProductAddon(ProductAddon pa, CartProductAddonModel cpa)
        {
            Id = pa.Id;
            ArabicName = pa.ArabicName;
            EnglishName = pa.EnglishName;
            IsSelected = cpa.IsSelected;
            AddonType = pa.AddonType;
            Choices = new List<CartProductAddonChoice>();
            NumericAddonMinimum = pa.NumericAddonMinimum;
            NumericAddonMaximum = pa.NumericAddonMaximum;
            IsRequired = pa.IsRequired;
            IsPaid = pa.IsPaid;
            Price = pa.Price;
            Count = cpa.Count;
            ActiveByDefault = pa.ActiveByDefault;
            ExternalId = pa.ExternalId;
        }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public bool IsSelected { get; set; }

        public ProductAddonType AddonType { get; set; }

        public List<CartProductAddonChoice> Choices { get; set; }

        public int NumericAddonMinimum { get; set; }

        public int NumericAddonMaximum { get; set; }

        public bool IsRequired { get; set; }

        public bool IsPaid { get; set; }

        public decimal Price { get; set; }

        public int Count { get; set; }

        public decimal TotalAmount { get; set; }

        public bool ActiveByDefault { get; set; }

        public string ExternalId { get; set; }
    }
}
