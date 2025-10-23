using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Employees.Stores
{
    public class AddBranchViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorStoreNotFound")]
        public string StoreId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Address { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [DoubleRangeRule(min: -180, max: 180)]
        public string Latitude { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [DoubleRangeRule(min: -180, max: 180)]
        public string Longitude { get; set; }
    }
}
