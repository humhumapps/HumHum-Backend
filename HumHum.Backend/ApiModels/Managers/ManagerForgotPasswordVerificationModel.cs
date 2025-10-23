using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Managers
{
    public class ManagerForgotPasswordVerificationModel
    {
        [Required(ErrorMessage = "errorRequiredEmail")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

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
