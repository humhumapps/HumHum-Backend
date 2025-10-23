using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    public class AddVehicleBrandViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string Name { get; set; }
    }
}
