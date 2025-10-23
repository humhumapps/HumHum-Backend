using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class EditBranchViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorBranchNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorStoreNotFound")]
        public string StoreId { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorEmployeeNotFound")]
        public string EmployeeId { get; set; }

        public string EssalyVendorId { get; set; }

        public string EssalyVendorName { get; set; }

        public string EssalyVendorNameAr { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Address { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [DoubleRangeRule(min: -180, max: 180)]
        public string Latitude { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [DoubleRangeRule(min: -180, max: 180)]
        public string Longitude { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Saturday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Saturday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Sunday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Sunday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Monday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Monday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Tuesday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Tuesday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Wednesday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Wednesday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Thursday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Thursday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Friday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Friday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsAvailable { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public BranchOrdersReceivingPlatform? OrdersReceivingPlatform { get; set; }

        public string ExternalBranchId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech && string.IsNullOrWhiteSpace(ExternalBranchId))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorGrubtechBranchIdIsRequired"]);
            }
        }
    }
}
