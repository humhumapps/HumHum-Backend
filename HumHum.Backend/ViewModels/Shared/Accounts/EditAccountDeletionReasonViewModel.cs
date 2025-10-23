using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class EditAccountDeletionReasonViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorAccountDeletionNotAvailable")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
