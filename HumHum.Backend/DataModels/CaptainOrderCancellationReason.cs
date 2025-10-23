using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainOrderCancellationReasons")]
    public class CaptainOrderCancellationReason : OrderCancellationReason
    {
        public const string ArabicNameUniqueIndex = "captain_order_cancellation_reason_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "captain_order_cancellation_reason_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
