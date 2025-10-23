using HumHum.Backend.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientSupportTicketCategories")]
    public class ClientSupportTicketCategory : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "client_support_ticket_category_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "client_support_ticket_category_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public List<ClientSupportTicketSubcategory> Subcategories { get; set; }

        public int Position { get; set; }
    }
}
