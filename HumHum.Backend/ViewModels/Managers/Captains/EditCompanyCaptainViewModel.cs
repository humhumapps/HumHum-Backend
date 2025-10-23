using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Managers.Captains
{
    public class EditCompanyCaptainViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCaptainNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCityNotFound")]
        public string CityId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public AccountStatus AccountStatus { get; set; }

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

        [Password(false, 6, 16, false)]
        public string Password { get; set; }

        [PasswordEquality(false, "Password")]
        public string PasswordConfirmation { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [StringExactLength(true, 10)]
        public string IdNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public CaptainLicenseType? LicenseType { get; set; }

        [RegularExpression("^[0-9]{4,9}$", ErrorMessage = "errorInvalidSequenceNumber")]
        public string SequenceNumber { get; set; }

        public VehicleType VehicleType { get; set; }

        [LicensePlateLetters(true)]
        public string LicensePlateLetters { get; set; }

        [LicensePlateNumbers(true)]
        public string LicensePlateNumbers { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public VehicleLicenseType? VehicleLicenseType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool HasSalary { get; set; }

        public decimal Salary { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }

        public List<string> CaptainImagesUrls { get; set; }

        public List<string> DeletedImageUrls { get; set; } = new List<string>();

        public IFormFileCollection CaptainDocumentsImages { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ProfilePhoto == null && string.IsNullOrWhiteSpace(ProfilePhotoUrl))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorProfilePhoto"]);
            }
        }
    }
}
