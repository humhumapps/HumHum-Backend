using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }
}
