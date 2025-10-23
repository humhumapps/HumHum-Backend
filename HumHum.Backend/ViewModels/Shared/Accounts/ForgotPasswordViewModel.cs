using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }
    }
}
