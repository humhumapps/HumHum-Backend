using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.Attributes
{
    public class StringRange : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly int minimum;
        private readonly int maximum;

        public StringRange(bool isRequired, int minimum, int maximum)
        {
            this.isRequired = isRequired;
            this.minimum = minimum;
            this.maximum = maximum;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (value is not string)
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidValue"], new string[] { context.MemberName });

            string stringValue = value as string;

            if (!isRequired && stringValue == null)
            {
                return ValidationResult.Success;
            }

            if (isRequired && string.IsNullOrWhiteSpace(stringValue))
            {
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            if (stringValue.Length < minimum || stringValue.Length > maximum)
            {
                string errorMessage = ErrorMessage != null ? localizer[ErrorMessage] : string.Format(localizer["errorStringRange"], minimum, maximum);

                return new ValidationResult(errorMessage, new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }
    }
}
