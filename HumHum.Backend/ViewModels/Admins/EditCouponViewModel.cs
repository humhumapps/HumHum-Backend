using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins
{
    public class EditCouponViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorCouponNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string SerialNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DiscountTargetType DiscountType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DiscountAmountType AmountType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Amount { get; set; }

        [MinimumInteger(false, 1)]
        public int? UsageLimit { get; set; }

        [MinimumDecimal(false, "0.01")]
        public decimal? PurchaseAmount { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsCashback { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsForNewClients { get; set; }

        public DateTime? BeginningDate { get; set; }

        public DateTime? ExpirationDate { get; set; }

        public List<string> TargetStores { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsActive { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (AmountType == DiscountAmountType.Percentage && Amount > 100)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorInvalidPercentageValue"], new string[] { nameof(Amount) });
            }

            if (Amount < 0)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                string errorMessage = string.Format(localizer["errorNumericMinimum"], 0);

                yield return new ValidationResult(errorMessage, new string[] { nameof(Amount) });
            }

            if (BeginningDate >= ExpirationDate)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorInvalidDates"], new string[] { nameof(BeginningDate), nameof(ExpirationDate) });
            }

            if (TargetStores?.Count > 0 && TargetStores.Any(s => !ObjectId.TryParse(s, out _)))
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorInvalidStoreId"], new string[] { nameof(TargetStores) });
            }
        }
    }
}
