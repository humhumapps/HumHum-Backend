using HumHum.Backend.Attributes;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Employees
{
    public class BranchProductsModel
    {
        [DatabaseObjectId(true)]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public List<BranchProductModel> Products { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsAvailable { get; set; }
    }
}
