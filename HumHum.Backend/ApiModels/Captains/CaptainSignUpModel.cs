using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Captains
{
    public class CaptainSignUpModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorCityRequired")]
        [DatabaseObjectId(true, ErrorMessage = "errorInvalidCity")]
        public string CityId { get; set; }

        [Required(ErrorMessage = "errorNameRequired")]
        [Words(true, 3, ErrorMessage = "errorFullName")]
        public string Name { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        public DateTime? Birthdate { get; set; }

        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredPassword")]
        [Password(true, 6, 16, false)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredPasswordConfirmation")]
        [PasswordEquality(true, "Password")]
        public string PasswordConfirmation { get; set; }

        [Required(ErrorMessage = "errorRequiredGender")]
        public Gender Gender { get; set; }

        [Required(ErrorMessage = "errorRequiredIdNumber")]
        [StringExactLength(true, 10, ErrorMessage = "errorInvalidIdNumber")]
        public string IdNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredVehicleNumber")]
        [VehicleNumber(true, VehicleLettersComponent.All)]
        public string VehicleNumber { get; set; }

        //[Required(ErrorMessage = "errorRequiredSequenceNumber")]
        [RegularExpression("^[0-9]{4,9}$", ErrorMessage = "errorInvalidSequenceNumber")]
        public string SequenceNumber { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleBrandNotFound")]
        public string VehicleBrandId { get; set; }

        public string OtherVehicleBrandName { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleModelNotFound")]
        public string VehicleModelId { get; set; }

        public string OtherVehicleModelName { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string Token { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(VehicleBrandId) && string.IsNullOrWhiteSpace(OtherVehicleBrandName))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorVehicleBrand"]);
            }

            if (string.IsNullOrWhiteSpace(VehicleModelId) && string.IsNullOrWhiteSpace(OtherVehicleModelName))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorVehicleModel"]);
            }
        }
    }
}
