using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Accounts
{
    public class SignUpModel
    {
        [Required(ErrorMessage = "errorNameRequired")]
        public string Name { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredPassword")]
        [Password(true, 6, 16, false)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredPasswordConfirmation")]
        [PasswordEquality(true, "Password")]
        public string PasswordConfirmation { get; set; }

        [Required(ErrorMessage = "errorRequiredGender")]
        public Gender Gender { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string Token { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
