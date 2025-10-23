using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    public class AddSupportTicketSubcategoryViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string SupportTicketCategoryId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
