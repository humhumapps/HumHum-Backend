using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class CreateOrderModel : IValidatableObject
    {
        public ObjectId? BranchId { get; set; }

        public DefinedLocation CustomStore { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public bool IsRegisteredStore { get; set; }

        [StringLength(4000)]
        public string Note { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if ((IsRegisteredStore && BranchId == null) || (!IsRegisteredStore && CustomStore?.Location == null))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorPickUpLocation"]);
            }

            if (DropOffLocation?.Location == null)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorDropOffLocationIsRequired"]);
            }
        }
    }
}
