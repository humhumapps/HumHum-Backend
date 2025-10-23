using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Account
{
    public class ForgotPasswordModel
    {
        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }


        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
