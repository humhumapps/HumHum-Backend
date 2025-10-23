using HumHum.Backend.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainSupportTicketCategories")]
    public class CaptainSupportTicketCategory : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "captain_support_ticket_category_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "captain_support_ticket_category_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public List<CaptainSupportTicketSubcategory> Subcategories { get; set; }

        public int Position { get; set; }
    }
}
