using HumHum.Backend.Extensions;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HumHum.Backend.Attributes
{
    public class VehicleNumber : ValidationAttribute
    {
        private readonly bool isRequired;
        private readonly VehicleLettersComponent component;

        public VehicleNumber(bool isRequired, VehicleLettersComponent component)
        {
            this.isRequired = isRequired;
            this.component = component;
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

            if (component == VehicleLettersComponent.All && value.Length != 10)
            {
                return new ValidationResult(localizer["errorInvalidVehicleNumberLength"], new string[] { context.MemberName });
            }

            string vehicleNumberNoWhitespaces = value.RemoveWhitespaces();

            if (component == VehicleLettersComponent.All || component == VehicleLettersComponent.NumbersOnly)
            {
                string numbersOnly = component == VehicleLettersComponent.NumbersOnly ? vehicleNumberNoWhitespaces : vehicleNumberNoWhitespaces.SubstringSafely(0, 4);

                if (!Regex.IsMatch(numbersOnly, "^[0-9\u0660-\u0669]{4}$"))
                {
                    return new ValidationResult(localizer["errorInvalidVehicleNumberNumbers"], new string[] { context.MemberName });
                }
            }

            if (component == VehicleLettersComponent.All || component == VehicleLettersComponent.LettersOnly)
            {
                string lettersOnly = component == VehicleLettersComponent.LettersOnly ? vehicleNumberNoWhitespaces : vehicleNumberNoWhitespaces.SubstringSafely(4, 3);

                if (!Regex.IsMatch(lettersOnly, "^[ا ب ح د ر س ص ط ع ق ك ل م ن ه و ى]{3}$"))
                {
                    return new ValidationResult(localizer["errorInvalidVehicleNumberLetters"], new string[] { context.MemberName });
                }
            }

            return ValidationResult.Success;
        }
    }

    public enum VehicleLettersComponent
    {
        All,
        LettersOnly,
        NumbersOnly
    }
}
