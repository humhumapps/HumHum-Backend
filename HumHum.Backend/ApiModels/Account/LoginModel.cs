using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Account
{
    public class LoginModel
    {
        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredPassword")]
        public string Password { get; set; }

        public string Token { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public int DeviceType { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
