using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    public class EditSupportTicketCategoryViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
