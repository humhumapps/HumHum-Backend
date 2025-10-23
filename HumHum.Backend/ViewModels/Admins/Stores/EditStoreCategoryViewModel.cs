using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class EditStoreCategoryViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCAuthorityId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCCategoryId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }

        public string ImageUrl { get; set; }

        public IFormFile Image { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsActive { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Image == null && string.IsNullOrWhiteSpace(ImageUrl))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorStoreCategoryImage"]);
            }
        }
    }
}
