using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Accounts
{
    public class OtpSignUpModel
    {
        [Required(ErrorMessage = "errorNameRequired")]
        public string Name { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        //[Required(ErrorMessage = "errorRequiredGender")]
        public Gender? Gender { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string Token { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
