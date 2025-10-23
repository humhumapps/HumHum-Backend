using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    public class EditVehicleBrandViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorVehicleBrandNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Name { get; set; }
    }
}
