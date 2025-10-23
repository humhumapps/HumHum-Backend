using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Account
{
    public class ForgotPasswordVerificationModel
    {
        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredVerificationCode")]
        public string VerificationCode { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string Token { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public int DeviceType { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
