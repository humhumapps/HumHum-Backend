using HumHum.Backend.Attributes;
using MongoDB.Bson;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace HumHum.Backend.DataModels
{
    [Collection("Admins")]
    public class Admin : DatabaseDocument
    {
        public const string MobileNumberUniqueIndex = "admin_mobile_number_unique_index";
        public const string EmailUniqueIndex = "admin_email_unique_index";

        public const string CaptainsPermission = "captains_permission";
        public const string CaptainsTransactionsPermission = "captains_transactions_permission";
        public const string CaptainsDocumentsCategoriesPermission = "captains_documents_categories_permission";
        public const string CitiesPermission = "cities_permission";
        public const string ClientsPermission = "clients_permission";
        public const string ClientsTransactionsPermission = "clients_transactions_permission";
        public const string StoresPermission = "stores_permission";
        public const string StoresCategoriesPermission = "stores_categories_permission";
        public const string StoresProductsPermission = "stores_products_permission";
        public const string BranchesPermission = "branches_permission";
        public const string StoresTransactionsPermission = "stores_transactions_permission";
        public const string StoresTaxesPermission = "stores_taxes_permission";
        public const string WorkSchedulesPermission = "work_schedules_permission";
        public const string OffersPermission = "offers_permission";
        public const string CouponsPermission = "coupons_permission";
        public const string OrdersPermission = "orders_permission";
        public const string CaptainsTechnicalSupportPermission = "captains_technical_support_permission";
        public const string ClientsTechnicalSupportPermission = "clients_technical_support_permission";
        public const string EmployeesTechnicalSupportPermission = "employees_technical_support_permission";
        public const string EmployeesPermission = "employees_permission";
        public const string OperationsPermission = "operations_permission";
        public const string AdvertisementsPermission = "advertisements_permission";
        public const string NotificationsPermission = "notifications_permission";
        public const string ReportsPermission = "reports_permission";
        public const string ApiKeysPermission = "api_keys_permission";
        public const string SettingsPermission = "settings_permission";
        public const string CompaniesPermission = "companies_permission";
        public const string CompaniesTransactionsPermission = "companies_transactions_permission";
        public const string VehiclesBrandsPermission = "vehicles_brands_permission";

        [JsonIgnore]
        public string Password { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public string ProfilePhoto { get; set; }

        public AdminAccountType AccountType { get; set; }

        public List<AdminPermission> Permissions { get; set; }

        public ObjectId? Uid { get; set; }

        [JsonIgnore]
        public string Token { get; set; }

        [JsonIgnore]
        public string Language { get; set; }

        public bool IsAuthorized(string permissionCode)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            AdminPermission permission = Permissions.Where(p => p.Code == permissionCode).FirstOrDefault();

            return permission?.IsEnabled == true && permission?.ReadAccess == true;
        }

        public bool IsAuthorizedInAny(params string[] permissionsCodes)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            AdminPermission permission = Permissions.Where(p => permissionsCodes.Any(permissionCode => p.Code == permissionCode)).FirstOrDefault();

            return permission?.IsEnabled == true && permission?.ReadAccess == true;
        }

        public bool IsAuthorizedInAll(params string[] permissionsCodes)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            bool isAuthorized = permissionsCodes.All(permissionCode =>
            {
                AdminPermission permission = Permissions.FirstOrDefault(p => p.Code == permissionCode);

                return permission?.IsEnabled == true && permission?.ReadAccess == true;
            });

            return isAuthorized;
        }

        public bool CanAdd(string permissionCode)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            AdminPermission permission = Permissions.Where(p => p.Code == permissionCode).FirstOrDefault();

            return permission?.IsEnabled == true && permission?.AddAccess == true;
        }

        public bool CanWrite(string permissionCode)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            AdminPermission permission = Permissions.Where(p => p.Code == permissionCode).FirstOrDefault();

            return permission?.IsEnabled == true && permission?.WriteAccess == true;
        }

        public bool CanDelete(string permissionCode)
        {
            if (AccountType == AdminAccountType.SystemManager)
                return true;

            AdminPermission permission = Permissions.Where(p => p.Code == permissionCode).FirstOrDefault();

            return permission?.IsEnabled == true && permission?.DeleteAccess == true;
        }
    }
}
