using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins.Employees
{
    public class EditEmployeeViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorEmployeeNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [MinLength(length: 3, ErrorMessage = "errorMinUsername")]
        public string Username { get; set; }

        [Password(isRequired: false, minimumLength: 6, maximumLength: 16)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(isRequired: true, minWords: 2)]
        public string Name { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, "SA")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel CaptainsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel CaptainsTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel ClientsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel ClientsTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel StoresPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel BranchesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel StoresTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel OrdersPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel CaptainsTechnicalSupportPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public EmployeePermissionViewModel ClientsTechnicalSupportPermission { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!AllPermissions.Any(r => r.Value.IsEnabled && (r.Value.ReadAccess || r.Value.WriteAccess || r.Value.DeleteAccess)))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorNoPermissions"]);
            }
        }

        public Dictionary<string, EmployeePermissionViewModel> AllPermissions => new Dictionary<string, EmployeePermissionViewModel>
        {
            { Employee.CaptainsPermission, CaptainsPermission },
            { Employee.CaptainsTransactionsPermission, CaptainsTransactionsPermission },
            { Employee.ClientsPermission, ClientsPermission },
            { Employee.ClientsTransactionsPermission, ClientsTransactionsPermission },
            { Employee.StoresPermission, StoresPermission },
            { Employee.BranchesPermission, BranchesPermission },
            { Employee.StoresTransactionsPermission, StoresTransactionsPermission },
            { Employee.OrdersPermission, OrdersPermission },
            { Employee.CaptainsTechnicalSupportPermission, CaptainsTechnicalSupportPermission },
            { Employee.ClientsTechnicalSupportPermission, ClientsTechnicalSupportPermission },
        };
    }
}
