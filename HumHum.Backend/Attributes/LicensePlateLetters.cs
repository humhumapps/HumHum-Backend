using HumHum.Backend.Extensions;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HumHum.Backend.Attributes
{
    public class LicensePlateLetters : ValidationAttribute
    {
        private readonly bool isRequired;

        public LicensePlateLetters(bool isRequired)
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

            string licensePlateLettersNoWhitespaces = value.RemoveWhitespaces();

            if (licensePlateLettersNoWhitespaces.Length < 1 || licensePlateLettersNoWhitespaces.Length > 3)
            {
                return new ValidationResult(localizer["errorInvalidLicensePlateLetters"], new string[] { context.MemberName });
            }

            if (!Regex.IsMatch(licensePlateLettersNoWhitespaces, "^[ا ب ح د ر س ص ط ع ق ك ل م ن ه و ى]*$"))
            {
                return new ValidationResult(localizer["errorInvalidLicensePlateLetters"], new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }
    }
}
