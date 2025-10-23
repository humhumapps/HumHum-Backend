using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.Attributes
{
    public class MinimumInteger : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly int minimum;

        public MinimumInteger(bool isRequired, int minimum)
        {
            this.isRequired = isRequired;
            this.minimum = minimum;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (value is not int && value != null)
                return new ValidationResult(localizer["errorInvalidValue"], new string[] { context.MemberName });

            int? integerValue = value as int?;

            if (!isRequired && integerValue == null)
            {
                return ValidationResult.Success;
            }

            if (isRequired && integerValue == null)
            {
                return new ValidationResult(localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            if (integerValue < minimum)
            {
                string errorMessage = string.Format(localizer["errorNumericMinimum"], minimum);

                return new ValidationResult(errorMessage, new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }
    }
}
