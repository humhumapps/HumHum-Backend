using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    public class EditCaptainViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCaptainNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorCompanyNotFound")]
        public string CompanyId { get; set; }

        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCityNotFound")]
        public string CityId { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorEmployeeNotFound")]
        public string EmployeeId { get; set; }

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

        //[Required(ErrorMessage = "errorRequiredField")]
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

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleBrandNotFound")]
        public string VehicleBrandId { get; set; }

        public string OtherVehicleBrandName { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorVehicleModelNotFound")]
        public string VehicleModelId { get; set; }

        public string OtherVehicleModelName { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }

        public List<string> CaptainImagesUrls { get; set; }

        public List<string> DeletedImageUrls { get; set; } = new List<string>();

        public IFormFileCollection CaptainDocumentsImages { get; set; }

        public bool SendCaptainDataToTga { get; set; }

        public bool DeleteCaptainFromTga { get; set; }

        public bool SendCaptainToCITC { get; set; }

        public string CITCRegionId { get; set; }

        public string CITCCityId { get; set; }

        public string CITCIdentityTypeId { get; set; }

        public string CITCCarTypeId { get; set; }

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

            if (SendCaptainDataToTga && DeleteCaptainFromTga)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorEitherSelectRegisterOrDeleteForTGA"]);
            }

            if (ProfilePhoto == null && string.IsNullOrWhiteSpace(ProfilePhotoUrl))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorProfilePhoto"]);
            }

            if (SendCaptainToCITC && string.IsNullOrWhiteSpace(CITCRegionId))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(CITCRegionId) });
            }

            if (SendCaptainToCITC && string.IsNullOrWhiteSpace(CITCCityId))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(CITCCityId) });
            }

            if (SendCaptainToCITC && string.IsNullOrWhiteSpace(CITCIdentityTypeId))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(CITCIdentityTypeId) });
            }

            if (SendCaptainToCITC && string.IsNullOrWhiteSpace(CITCCarTypeId))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(CITCCarTypeId) });
            }
        }
    }
}
