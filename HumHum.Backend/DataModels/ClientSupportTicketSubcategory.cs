namespace HumHum.Backend.DataModels
{
    public class ClientSupportTicketSubcategory : DatabaseDocument
    {
        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public int Position { get; set; }
    }
}
