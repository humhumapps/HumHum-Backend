using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.Attributes
{
    public class Password : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly int minimumLength;
        private readonly int maximumLength;
        private readonly bool containOneLetter;
        private readonly bool containOneUpperCase;
        private readonly bool containSpecialSymbol;

        public Password(bool isRequired, int minimumLength, int maximumLength, bool containOneLetter = true,
            bool containOneUpperCase = false, bool containSpecialSymbol = false)
        {
            this.isRequired = isRequired;
            this.minimumLength = minimumLength;
            this.maximumLength = maximumLength;
            this.containOneLetter = containOneLetter;
            this.containOneUpperCase = containOneUpperCase;
            this.containSpecialSymbol = containSpecialSymbol;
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

            if (value.Length < minimumLength)
                return new ValidationResult(string.Format(localizer["errorMinPassword"], minimumLength), new string[] { context.MemberName });

            if (value.Length > maximumLength)
                return new ValidationResult(string.Format(localizer["errorMaxPassword"], maximumLength), new string[] { context.MemberName });

            if (containOneLetter && !value.Any(c => char.IsLetter(c)))
                return new ValidationResult(localizer["errorLetterInPassword"], new string[] { context.MemberName });

            if (containOneUpperCase && !value.Any(c => char.IsUpper(c)))
                return new ValidationResult(localizer["errorCapitalLetterInPassword"], new string[] { context.MemberName });

            if (containSpecialSymbol && value.Any(c => !char.IsLetterOrDigit(c)))
                return new ValidationResult(localizer["errorSpecialCharInPassword"], new string[] { context.MemberName });

            return ValidationResult.Success;
        }
    }
}
