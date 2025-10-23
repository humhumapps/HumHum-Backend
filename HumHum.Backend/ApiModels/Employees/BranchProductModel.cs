using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchProductModel
    {
        [DatabaseObjectId(true)]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsAvailable { get; set; }
    }
}
