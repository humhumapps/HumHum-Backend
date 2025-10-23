using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Employees
{
	public class EmployeeUpdateProfileModel
    {
        [Required(ErrorMessage = "errorNameRequired")]
        public string Name { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }
    }
}
