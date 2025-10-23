using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class EditStoreViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorStoreNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorStoresCategories")]
        public List<string> StoresCategories { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public AmountType? CommissionType { get; set; }

        public decimal? CommissionAmount { get; set; }

        public string ImageUrl { get; set; }

        public IFormFile Image { get; set; }

        public List<string> MenuImagesUrls { get; set; }

        public List<string> DeletedImageUrls { get; set; } = new List<string>();

        public IFormFileCollection MenuImages { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsActive { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsCashOnly { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool AddToTopList { get; set; }

        public int? TopListPosition { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (StoresCategories == null || StoresCategories.Count < 1)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorStoresCategories"], new string[] { nameof(StoresCategories) });
            }

            if (StoresCategories?.Count > 0 && StoresCategories.Any(s => !ObjectId.TryParse(s, out _)))
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorInvalidStoresCategories"], new string[] { nameof(StoresCategories) });
            }

            if (Image == null && string.IsNullOrWhiteSpace(ImageUrl))
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorStoreImage"]);
            }

            /*            if (CommissionType == null && CommissionAmount != null)
                        {
                            localizer = validationContext.GetService<IStringLocalizer<SharedResource>>();

                            yield return new ValidationResult(localizer["errorCommissionType"], new string[] { nameof(CommissionType) });
                        }*/

            if (CommissionType != null && CommissionAmount == null)
            {
                localizer = validationContext.GetService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorCommissionAmount"], new string[] { nameof(CommissionAmount) });
            }

            if (AddToTopList && !(TopListPosition > 0))
            {
                localizer = validationContext.GetService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorTopListPosition"], new string[] { nameof(TopListPosition) });
            }
        }
    }
}
