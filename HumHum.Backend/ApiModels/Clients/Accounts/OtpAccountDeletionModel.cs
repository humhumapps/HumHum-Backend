using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Accounts
{
    public class OtpAccountDeletionModel : IValidatableObject
    {
        [DatabaseObjectId(false, ErrorMessage = "errorInvalidDeletionReason")]
        public string DeletionReasonId { get; set; }

        public string OtherDeletionReason { get; set; }

        [Required(ErrorMessage = "errorGeneral")]
        public string DeviceId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DeletionReasonId == null && string.IsNullOrWhiteSpace(OtherDeletionReason))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorDeletionReasonIsRequired"]);
            }
        }
    }
}
