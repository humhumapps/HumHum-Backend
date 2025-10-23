using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientOrderCancellationReason")]
    public class ClientOrderCancellationReason : OrderCancellationReason
    {
        public const string ArabicNameUniqueIndex = "client_order_cancellation_reason_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "client_order_cancellation_reason_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
