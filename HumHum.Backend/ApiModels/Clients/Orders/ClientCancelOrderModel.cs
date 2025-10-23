using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class ClientCancelOrderModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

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
