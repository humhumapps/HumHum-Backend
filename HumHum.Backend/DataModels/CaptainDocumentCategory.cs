using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsDocumentsCategories")]
    public class CaptainDocumentCategory : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "captain_document_category_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "captain_document_category_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
