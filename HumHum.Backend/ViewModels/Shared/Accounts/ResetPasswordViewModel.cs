using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "errorResetLink")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorResetLink")]
        public string Code { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [DataType(DataType.Password)]
        [Required(ErrorMessage = "errorRequiredField")]
        [Password(true, 6, 16)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Required(ErrorMessage = "errorRequiredField")]
        [PasswordEquality(true, "Password")]
        public string ConfirmPassword { get; set; }
    }
}
