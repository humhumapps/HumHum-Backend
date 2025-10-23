using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    public class AddCaptainDueViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCaptainNotFound")]
        public string CaptainId { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DateTime TimeAdded { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "errorRequiredField")]
        public CaptainDueType DueType { get; set; } = CaptainDueType.PlatformFees;

        public string OtherDueType { get; set; }

        public string Note { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DueType == CaptainDueType.Other && string.IsNullOrWhiteSpace(OtherDueType))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorTransactionType"]);
            }
        }
    }
}
