using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    public class EditCityViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorCityNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCRegionId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCCityId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public ServiceStatus ServiceStatus { get; set; }

        public string ServiceZone { get; set; }

        public List<string> TargetStores { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer;

            if (ServiceStatus != ServiceStatus.NotAvailable && string.IsNullOrWhiteSpace(ServiceZone))
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorServiceZoneRequired"]);
            }

            if (ServiceStatus == ServiceStatus.Partial)
            {
                if (TargetStores?.Count < 1)
                {
                    localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                    yield return new ValidationResult(localizer["errorServiceZoneStores"]);
                }

                if (TargetStores.Any(s => !ObjectId.TryParse(s, out _)))
                {
                    localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                    yield return new ValidationResult(localizer["errorInvalidStoreId"], new string[] { nameof(TargetStores) });
                }
            }
        }
    }
}
