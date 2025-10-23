using HumHum.Backend.Attributes;
using MongoDB.Bson;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Employees")]
    public class Employee : DatabaseDocument
    {
        public const string UsernameUniqueIndex = "employee_username_unique_index";
        public const string MobileNumberUniqueIndex = "employee_mobile_number_unique_index";
        public const string EmailUniqueIndex = "employee_email_unique_index";

        public const string CaptainsPermission = "captains_permission";
        public const string CaptainsTransactionsPermission = "captains_transactions_permission";
        public const string ClientsPermission = "clients_permission";
        public const string ClientsTransactionsPermission = "clients_transactions_permission";
        public const string StoresPermission = "stores_permission";
        public const string BranchesPermission = "branches_permission";
        public const string StoresTransactionsPermission = "stores_transactions_permission";
        public const string OrdersPermission = "orders_permission";
        public const string CaptainsTechnicalSupportPermission = "captains_technical_support_permission";
        public const string ClientsTechnicalSupportPermission = "clients_technical_support_permission";

        public string Username { get; set; }

        [JsonIgnore]
        public string Password { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        [JsonIgnore]
        public List<EmployeePermission> Permissions { get; set; }

        public string ProfilePhoto { get; set; }

        [JsonIgnore]
        public bool VerifiedMobileNumber { get; set; }

        [JsonIgnore]
        public AccountStatus AccountStatus { get; set; }

        [JsonIgnore]
        public DeviceType DeviceType { get; set; }

        public ObjectId? Uid { get; set; }

        [JsonIgnore]
        public string Token { get; set; }

        [JsonIgnore]
        public string Language { get; set; }

        public bool EnableNotifications { get; set; }

        public static new List<RelatedDocument> GetRelatedDocuments()
        {
            return new List<RelatedDocument>()
            {
                new RelatedDocument() { Type = typeof(EmployeeSupportChat), ForeignKey = nameof(EmployeeSupportChat.EmployeeId) }
            };
        }
    }
}
