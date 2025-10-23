using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Website.Captains
{
    public class RegisterViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCityNotFound")]
        public string CityId { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorCompanyNotFound")]
        public string CompanyId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(true, 3)]
        public string Name { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public Gender Gender { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, "SA")]
        public string MobileNumber { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DateTime? Birthdate { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Password(true, 6, 16, false)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [PasswordEquality(true, "Password")]
        public string PasswordConfirmation { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [StringExactLength(true, 10)]
        public string IdNumber { get; set; }

        public VehicleType VehicleType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [LicensePlateLetters(true)]
        public string LicensePlateLetters { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [LicensePlateNumbers(true)]
        public string LicensePlateNumbers { get; set; }

        [RegularExpression("^[0-9]{4,9}$", ErrorMessage = "errorInvalidSequenceNumber")]
        public string SequenceNumber { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleBrandNotFound")]
        public string VehicleBrandId { get; set; }

        public string OtherVehicleBrandName { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleModelNotFound")]
        public string VehicleModelId { get; set; }

        public string OtherVehicleModelName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public IFormFile ProfilePhoto { get; set; }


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
