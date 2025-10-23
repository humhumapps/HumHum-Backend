using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Managers
{
    public class ManagerForgotPasswordModel
    {
        [Required(ErrorMessage = "errorRequiredEmail")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
