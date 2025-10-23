using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    public class AddSupportTicketCategoryViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
