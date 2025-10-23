using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientAccountDeletionReasons")]
    public class ClientAccountDeletionReason : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "client_account_deletion_reason_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "client_account_deletion_reason_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
