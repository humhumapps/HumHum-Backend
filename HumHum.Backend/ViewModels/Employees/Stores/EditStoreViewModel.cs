using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Employees.Stores
{
    public class EditStoreViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorStoreNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string CategoryId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        public string ImageUrl { get; set; }

        public IFormFile Image { get; set; }

        public List<string> MenuImagesUrls { get; set; }

        public List<string> DeletedImageUrls { get; set; } = new List<string>();

        public IFormFileCollection MenuImages { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (Image == null && string.IsNullOrWhiteSpace(ImageUrl))
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorStoreImage"]);
            }
        }
    }
}
