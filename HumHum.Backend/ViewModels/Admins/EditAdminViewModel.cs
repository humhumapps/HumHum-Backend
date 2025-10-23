using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins
{
    public class EditAdminViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorAdminNotFound")]
        public string Id { get; set; }

        [Password(isRequired: false, minimumLength: 6, maximumLength: 16)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(isRequired: true, minWords: 2)]
        public string Name { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, null)]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        public AdminAccountType AccountType { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CaptainsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CaptainsTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CaptainsDocumentsCategoriesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CitiesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel ClientsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel ClientsTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel StoresPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel StoresCategoriesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel StoresProductsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel BranchesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel StoresTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel StoresTaxesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel WorkSchedulesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel OffersPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CouponsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel OrdersPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CaptainsTechnicalSupportPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel ClientsTechnicalSupportPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel EmployeesTechnicalSupportPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel EmployeesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel OperationsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel AdvertisementsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel NotificationsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel ReportsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel ApiKeysPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel SettingsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CompaniesPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel CompaniesTransactionsPermission { get; set; }

        [Required(ErrorMessage = "errorPermissionsRequired")]
        public AdminPermissionViewModel VehiclesBrandsPermission { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AccountType == AdminAccountType.Employee && !AllPermissions.Any(r => r.Value.IsEnabled && (r.Value.ReadAccess || r.Value.AddAccess || r.Value.WriteAccess || r.Value.DeleteAccess)))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorNoPermissions"]);
            }
        }

        public Dictionary<string, AdminPermissionViewModel> AllPermissions => new Dictionary<string, AdminPermissionViewModel>
        {
            { Admin.CaptainsPermission, CaptainsPermission },
            { Admin.CaptainsTransactionsPermission, CaptainsTransactionsPermission },
            { Admin.CaptainsDocumentsCategoriesPermission, CaptainsDocumentsCategoriesPermission },
            { Admin.CitiesPermission, CitiesPermission },
            { Admin.ClientsPermission, ClientsPermission },
            { Admin.ClientsTransactionsPermission, ClientsTransactionsPermission },
            { Admin.StoresPermission, StoresPermission },
            { Admin.StoresCategoriesPermission, StoresCategoriesPermission },
            { Admin.StoresProductsPermission, StoresProductsPermission },
            { Admin.BranchesPermission, BranchesPermission },
            { Admin.StoresTransactionsPermission, StoresTransactionsPermission },
            { Admin.StoresTaxesPermission, StoresTaxesPermission },
            { Admin.WorkSchedulesPermission, WorkSchedulesPermission },
            { Admin.OffersPermission, OffersPermission },
            { Admin.CouponsPermission, CouponsPermission },
            { Admin.OrdersPermission, OrdersPermission },
            { Admin.CaptainsTechnicalSupportPermission, CaptainsTechnicalSupportPermission },
            { Admin.ClientsTechnicalSupportPermission, ClientsTechnicalSupportPermission },
            { Admin.EmployeesTechnicalSupportPermission, EmployeesTechnicalSupportPermission },
            { Admin.EmployeesPermission, EmployeesPermission },
            { Admin.OperationsPermission, OperationsPermission },
            { Admin.AdvertisementsPermission, AdvertisementsPermission },
            { Admin.NotificationsPermission, NotificationsPermission },
            { Admin.ReportsPermission, ReportsPermission },
            { Admin.ApiKeysPermission, ApiKeysPermission },
            { Admin.SettingsPermission, SettingsPermission },
            { Admin.CompaniesPermission, CompaniesPermission },
            { Admin.CompaniesTransactionsPermission, CompaniesTransactionsPermission },
            { Admin.VehiclesBrandsPermission, VehiclesBrandsPermission },
        };
    }
}
