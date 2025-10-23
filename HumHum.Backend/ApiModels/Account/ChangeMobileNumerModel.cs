using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Account
{
    public class ChangeMobileNumerModel
    {
        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }
    }
}
