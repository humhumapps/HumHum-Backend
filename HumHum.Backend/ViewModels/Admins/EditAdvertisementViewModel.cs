using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins
{
    public class EditAdvertisementViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorAdvertisementNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public AdvertisementType AdvertisementType { get; set; }

        public string Link { get; set; }

        public string StoreId { get; set; }

        public string ImageUrl { get; set; }

        public IFormFile Image { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (AdvertisementType == AdvertisementType.Link)
            {
                ValidationResult result = new UrlAttribute().GetValidationResult(Link, validationContext);

                if (result != ValidationResult.Success)
                {
                    yield return new ValidationResult(localizer["errorAdvertisementLink"], new string[] { nameof(Link) });
                }
            }

            if (AdvertisementType == AdvertisementType.Store)
            {
                ValidationResult result = new DatabaseObjectId(true).GetValidationResult(StoreId, validationContext);

                if (result != ValidationResult.Success)
                {
                    yield return new ValidationResult(localizer["errorAdvertisementStore"], new string[] { nameof(StoreId) });
                }
            }

            if (Image == null && string.IsNullOrWhiteSpace(ImageUrl))
            {
                yield return new ValidationResult(localizer["errorAdvertisementImage"]);
            }
        }
    }
}
