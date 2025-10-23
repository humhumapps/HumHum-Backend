using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    public class CouponUsage : DatabaseDocument
    {
        public ObjectId CouponId { get; set; }

        public string SerialNumber { get; set; }

        public DiscountTargetType DiscountType { get; set; }

        public decimal Amount { get; set; }

        public DiscountAmountType AmountType { get; set; }

        public decimal TotalValue { get; set; }

        public bool IsCashback { get; set; }
    }
}
