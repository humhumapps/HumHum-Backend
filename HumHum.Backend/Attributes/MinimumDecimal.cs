using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace HumHum.Backend.Attributes
{
    public class MinimumDecimal : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly decimal minimum;

        public MinimumDecimal(bool isRequired, string minimum)
        {
            this.isRequired = isRequired;
            this.minimum = decimal.Parse(minimum, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (value is not decimal && value != null)
                return new ValidationResult(localizer["errorInvalidValue"], new string[] { context.MemberName });

            decimal? decimalValue = value as decimal?;

            if (!isRequired && decimalValue == null)
            {
                return ValidationResult.Success;
            }

            if (isRequired && decimalValue == null)
            {
                return new ValidationResult(localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            if (decimalValue < minimum)
            {
                string errorMessage = string.Format(localizer["errorNumericMinimum"], minimum);

                return new ValidationResult(errorMessage, new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }
    }
}
