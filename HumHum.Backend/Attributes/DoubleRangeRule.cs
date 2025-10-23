using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace HumHum.Backend.Attributes
{
    public class DoubleRangeRule : ValidationAttribute
    {
        private readonly double max;
        private readonly double min;

        public DoubleRangeRule(double min, double max)
        {
            this.min = min;
            this.max = max;
        }

        protected override ValidationResult IsValid(object oValue, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (oValue is string == false || oValue == null)
                return new ValidationResult(localizer["errorInvalidValue"],
                    new string[] { context.MemberName });

            string stringValue = (oValue as string);

            if (double.TryParse(stringValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) == false)
            {
                return new ValidationResult(errorMessage: localizer["errorInvalidValue"],
                    new string[] { context.MemberName });
            }

            return value >= min && value <= max ? ValidationResult.Success : new ValidationResult(localizer["errorInvalidValue"],
                new string[] { context.MemberName });
        }
    }
}
