using HumHum.Backend.Attributes;

namespace HumHum.Backend.ViewModels.Shared.TechnicalSupport
{
    public class AddSupportTicketViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorAccountNotFound")]
        public string UserId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string SupportTicketCategoryId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorSubcategoryNotFound")]
        public string SupportTicketSubcategoryId { get; set; }
    }
}
