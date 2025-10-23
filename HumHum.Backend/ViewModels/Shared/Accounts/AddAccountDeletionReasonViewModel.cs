using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class AddAccountDeletionReasonViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
