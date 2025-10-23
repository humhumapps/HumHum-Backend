using HumHum.Backend.Attributes;
using Newtonsoft.Json;

namespace HumHum.Backend.DataModels
{
    [Collection("Companies")]
    public class Company : DatabaseDocument
    {
        public const string NameUniqueIndex = "company_name_unique_index";
        public const string ManagerMobileNumberUniqueIndex = "company_manager_mobile_number_unique_index";
        public const string ManagerEmailUniqueIndex = "company_manager_email_unique_index";

        public string Name { get; set; }

        public CompanyAccountType AccountType { get; set; }

        public string ManagerName { get; set; }

        public string ManagerMobileNumber { get; set; }

        public string ManagerEmail { get; set; }

        [JsonIgnore]
        public string ManagerPassword { get; set; }

        public string CompanyIban { get; set; }

        public AmountType? CommissionPerOrderType { get; set; }

        public decimal? CommissionPerOrder { get; set; }

        public decimal Wallet { get; set; }

        public bool AutomaticCaptainsPayouts { get; set; }

        public string ManagerLanguage;

        [JsonIgnore]
        public string Token { get; set; }
    }
}
