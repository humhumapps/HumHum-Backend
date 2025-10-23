using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using IbanNet.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Companies
{
    public class EditCompanyViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCompanyNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(isRequired: true, minWords: 1)]
        public string Name { get; set; }

        public CompanyAccountType AccountType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(isRequired: true, minWords: 2)]
        public string ManagerName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, null)]
        public string ManagerMobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string ManagerEmail { get; set; }

        [Password(isRequired: false, minimumLength: 6, maximumLength: 16)]
        public string ManagerPassword { get; set; }

        [Iban(ErrorMessage = "errorInvalidIban")]
        public string CompanyIban { get; set; }

        public AmountType? CommissionPerOrderType { get; set; }

        public decimal? CommissionPerOrder { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool AutomaticCaptainsPayouts { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (CommissionPerOrderType != null && CommissionPerOrder == null)
            {
                localizer = validationContext.GetService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorCommissionAmount"], new string[] { nameof(CommissionPerOrder) });
            }
        }
    }
}
