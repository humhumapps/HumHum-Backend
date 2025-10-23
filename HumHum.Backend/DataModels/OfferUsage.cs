using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    public class OfferUsage : DatabaseDocument
    {
        public ObjectId OfferId { get; set; }

        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public DiscountTargetType DiscountType { get; set; }

        public decimal Amount { get; set; }

        public DiscountAmountType AmountType { get; set; }

        public decimal TotalValue { get; set; }
    }
}
