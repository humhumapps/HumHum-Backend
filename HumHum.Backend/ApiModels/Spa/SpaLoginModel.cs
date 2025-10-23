using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Spa
{
    public class SpaLoginModel
    {
        [Required(ErrorMessage = "errorRequiredEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredPassword")]
        public string Password { get; set; }
    }
}
