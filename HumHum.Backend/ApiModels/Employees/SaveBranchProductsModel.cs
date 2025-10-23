using HumHum.Backend.Attributes;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Employees
{
    public class SaveBranchProductsModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorBranchNotFound")]
        public string BranchId { get; set; }

        [Required]
        public List<BranchProductsModel> BranchProducts { get; set; }
    }
}
