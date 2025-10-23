using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class ProfileViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorAccountNotFound")]
        public string Id { get; set; }

        [Password(isRequired: false, minimumLength: 6, maximumLength: 16)]
        public string Password { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [Words(isRequired: true, minWords: 2)]
        public string Name { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, "SA")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }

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
