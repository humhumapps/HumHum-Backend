using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    public class EditVehicleModelViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorVehicleModelNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorVehicleBrandNotFound")]
        public string VehicleBrandId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Name { get; set; }
    }
}
