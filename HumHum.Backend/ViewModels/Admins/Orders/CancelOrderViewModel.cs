using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Orders
{
    public class CancelOrderViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public AccountType AccountType { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorInvalidCancellationReason")]
        public string CancellationReasonId { get; set; }

        public string OtherCancellationReason { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CancellationReasonId == null && string.IsNullOrWhiteSpace(OtherCancellationReason))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorCancellationMessageRequired"]);
            }
        }
    }
}
