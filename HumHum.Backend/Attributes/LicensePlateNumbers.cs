using HumHum.Backend.Extensions;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HumHum.Backend.Attributes
{
    public class LicensePlateNumbers : ValidationAttribute
    {
        private readonly bool isRequired;

        public LicensePlateNumbers(bool isRequired)
        {
            this.isRequired = isRequired;
        }

        protected override ValidationResult IsValid(object oValue, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (oValue is string == false && oValue != null)
                return new ValidationResult(localizer["errorInvalidValue"], new string[] { context.MemberName });

            string value = oValue as string;

            if (isRequired && string.IsNullOrWhiteSpace(value))
                return new ValidationResult(localizer["errorRequiredField"], new string[] { context.MemberName });

            if (!isRequired && string.IsNullOrEmpty(value))
                return ValidationResult.Success;

            string licensePlateNumbersNoWhitespaces = value.RemoveWhitespaces();

            if (licensePlateNumbersNoWhitespaces.Length < 1 || licensePlateNumbersNoWhitespaces.Length > 4)
            {
                return new ValidationResult(localizer["errorInvalidLicensePlateNumbers"], new string[] { context.MemberName });
            }

            if (!Regex.IsMatch(licensePlateNumbersNoWhitespaces, "^[0-9\u0660-\u0669]*$"))
            {
                return new ValidationResult(localizer["errorInvalidLicensePlateNumbers"], new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }
    }
}
