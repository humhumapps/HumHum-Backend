using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("StoresCategories")]
    public class StoreCategory : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "store_category_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "store_category_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }

        public string Image { get; set; }

        public bool IsActive { get; set; }

        public string CITCAuthorityId { get; set; }

        public string CITCCategoryId { get; set; }
    }
}
