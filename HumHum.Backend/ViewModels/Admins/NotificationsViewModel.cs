using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins
{
    public class NotificationsViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicTitle { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishTitle { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicMessage { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishMessage { get; set; }

        public string ArabicHtmlContent { get; set; }

        public string EnglishHtmlContent { get; set; }

        [Url(ErrorMessage = "errorInvalidValue")]
        public string Link { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public NotificationType NotificationType { get; set; }

        public List<string> TargetedCaptains { get; set; }

        public List<string> TargetedClients { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DateTime ExpirationDate { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string AdminPassword { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (NotificationType == NotificationType.SpecificCaptains && TargetedCaptains.Count < 1)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorSelectCaptains"], new string[] { nameof(TargetedCaptains) });
            }

            if (NotificationType == NotificationType.SpecificClients && TargetedClients.Count < 1)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorSelectClients"], new string[] { nameof(TargetedClients) });
            }
        }
    }
}
