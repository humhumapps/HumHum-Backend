namespace HumHum.Backend.DataModels
{
    public class CartProductAddonChoice : DatabaseDocument
    {
        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public bool IsSelected { get; set; }

        public bool IsPaid { get; set; }

        public decimal Price { get; set; }

        public bool ActiveByDefault { get; set; }

        public string ExternalId { get; set; }
    }
}
