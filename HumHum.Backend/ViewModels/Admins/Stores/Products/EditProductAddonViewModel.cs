using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class EditProductAddonViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorProductAddonNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string ProductsCategoryId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorProductNotFound")]
        public string ProductId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public ProductAddonType AddonType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool ActiveByDefault { get; set; }

        public int NumericAddonMinimum { get; set; }

        public int NumericAddonMaximum { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsRequired { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsPaid { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Price { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AddonType == ProductAddonType.Numeric && NumericAddonMinimum < 0)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorNumericAddonMinimum"]);
            }
            else if (AddonType == ProductAddonType.Numeric && NumericAddonMaximum < 1)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorNumericAddonMaximum"]);
            }
            else if (AddonType == ProductAddonType.Numeric && NumericAddonMaximum <= NumericAddonMinimum)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorNumericAddonLimits"]);
            }
        }
    }
}
