using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("StoresProducts")]
    public class StoreProducts : DatabaseDocument
    {
        public const string CategoryArabicNameUniqueIndex = "store_products_category_arabic_name_unique_index";
        public const string CategoryEnglishNameUniqueIndex = "store_products_category_english_name_unique_index";

        public ObjectId StoreId { get; set; }

        public string CategoryArabicName { get; set; }

        public string CategoryEnglishName { get; set; }

        public List<Product> Products { get; set; }

        public int Position { get; set; }

        public bool IsAvailable { get; set; }
    }
}
