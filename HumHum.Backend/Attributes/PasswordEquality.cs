using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace HumHum.Backend.Attributes
{
    public class PasswordEquality : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly string comparisonFieldName;

        public PasswordEquality(bool isRequired, string comparisonFieldName)
        {
            this.isRequired = isRequired;
            this.comparisonFieldName = comparisonFieldName;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (!isRequired && value == null)
            {
                return ValidationResult.Success;
            }

            if (isRequired && value == null)
            {
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            if (value is not string)
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidValue"], new string[] { context.MemberName });

            string stringValue = value as string;

            if (isRequired && string.IsNullOrWhiteSpace(stringValue))
            {
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            PropertyInfo otherField = context.ObjectType.GetProperty(comparisonFieldName);

            object otherFieldValue = otherField.GetValue(context.ObjectInstance, null);

            if (otherFieldValue is not string)
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorPasswordConfirmation"], new string[] { context.MemberName });

            if (stringValue != (otherFieldValue as string))
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorPasswordConfirmation"], new string[] { context.MemberName });

            return ValidationResult.Success;
        }
    }
}
