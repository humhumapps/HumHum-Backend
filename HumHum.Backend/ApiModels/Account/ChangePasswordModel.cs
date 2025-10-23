using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Account
{
    public class ChangePasswordModel
    {
        [Required(ErrorMessage = "errorRequiredPassword")]
        [Password(true, 6, 16, false)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredPasswordConfirmation")]
        [PasswordEquality(true, "Password")]
        public string PasswordConfirmation { get; set; }
    }
}
